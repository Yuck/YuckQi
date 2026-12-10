using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class JsonContract
{
    private const Int32 FingerprintLength = 16;

    private readonly StringBuilder _description = new();
    private readonly JsonSerializerOptions _options;
    private readonly Queue<Type> _pending = new();

    public JsonContract(JsonSerializerOptions options)
    {
        _options = options;
        _options.MakeReadOnly(true);
    }

    public String GetFingerprint(Type type)
    {
        var described = new HashSet<Type>();

        _description.Clear();
        _pending.Enqueue(type);

        while (_pending.TryDequeue(out var current))
        {
            if (described.Add(current))
                Describe(current);
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_description.ToString())))[..FingerprintLength];
    }

    private void Describe(Type type)
    {
        _description.Append('\n').Append(type);

        if (type.IsEnum)
            DescribeEnum(type);

        if (TryGetTypeInfo(type, out var info))
            DescribeTypeInfo(info);

        if (info is not null && info.Kind != JsonTypeInfoKind.None)
            return;

        foreach (var argument in type.GetGenericArguments())
            _pending.Enqueue(argument);
    }

    private void DescribeEnum(Type type)
    {
        foreach (var name in Enum.GetNames(type))
            _description.Append(';').Append(name).Append('=').Append(Enum.Format(type, Enum.Parse(type, name), "D"));
    }

    private void DescribeMember(String name, Type? type)
    {
        if (type is null)
            return;

        _description.Append(';').Append(name).Append(':').Append(type);
        _pending.Enqueue(type);
    }

    private void DescribeTypeInfo(JsonTypeInfo info)
    {
        var converterType = info.Converter.GetType();
        if (converterType.Assembly != typeof(JsonSerializer).Assembly)
            _description.Append(";converter:").Append(converterType);

        DescribeMember("key", info.KeyType);
        DescribeMember("element", info.ElementType);

        if (info.Kind == JsonTypeInfoKind.Object)
        {
            foreach (var property in info.Properties.Where(t => t.Get is not null || t.Set is not null).OrderBy(t => t.Name, StringComparer.Ordinal))
            {
                DescribeMember($"property {property.Name}", property.PropertyType);

                if (property.CustomConverter is not null)
                    _description.Append(';').Append(property.CustomConverter.GetType());
            }
        }

        if (info.PolymorphismOptions is not { } polymorphism)
            return;

        foreach (var derived in polymorphism.DerivedTypes)
            DescribeMember($"derived {derived.TypeDiscriminator}", derived.DerivedType);
    }

    private Boolean TryGetTypeInfo(Type type, [NotNullWhen(true)] out JsonTypeInfo? info)
    {
        try
        {
            return _options.TryGetTypeInfo(type, out info);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            info = null;

            return false;
        }
    }
}
