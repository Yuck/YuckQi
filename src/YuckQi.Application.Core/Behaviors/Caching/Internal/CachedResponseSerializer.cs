using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;
using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Validation.Extensions;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class CachedResponseSerializer<TResponse>
{
    private const String TypePropertyName = "type";
    private const String ValuePropertyName = "value";

    private static readonly JsonSerializerOptions DefaultSerializerOptions = new JsonSerializerOptions().AddResultJsonConverters();
    private static readonly ConditionalWeakTable<JsonSerializerOptions, String> TypeTags = [];

    private readonly JsonSerializerOptions _options;

    public CachedResponseSerializer(JsonSerializerOptions? options)
    {
        _options = options ?? DefaultSerializerOptions;
    }

    public Boolean HasValidationErrors(TResponse response)
    {
        if (response is not IHasValidationResults { ValidationResults: { } results })
            return false;

        return results.Any(t => t is not null && ! t.IsValid);
    }

    public Boolean TryDeserialize(Byte[] bytes, [MaybeNullWhen(false)] out TResponse response)
    {
        response = default;

        using var document = JsonDocument.Parse(bytes);

        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            return false;
        if (! root.TryGetProperty(TypePropertyName, out var type))
            return false;
        if (type.ValueKind != JsonValueKind.String)
            return false;
        if (! String.Equals(type.GetString(), GetTypeTag(), StringComparison.Ordinal))
            return false;
        if (! root.TryGetProperty(ValuePropertyName, out var value))
            return false;

        var result = value.Deserialize<TResponse>(_options);
        if (result is null)
            return false;

        response = result;

        return true;
    }

    public Boolean TrySerialize(TResponse response, [NotNullWhen(true)] out Byte[]? bytes)
    {
        bytes = null;

        if (response is null)
            return false;

        var value = JsonSerializer.SerializeToUtf8Bytes(response, _options);
        if (! IsSameJson(value, JsonSerializer.SerializeToUtf8Bytes(response, response.GetType(), _options)))
            return false;

        var copy = JsonSerializer.Deserialize<TResponse>(value, _options);
        if (copy is null)
            return false;
        if (! IsSameJson(value, JsonSerializer.SerializeToUtf8Bytes(copy, _options)))
            return false;

        bytes = Wrap(value);

        return true;
    }

    private static String CreateTypeTag(JsonSerializerOptions options)
    {
        return $"{typeof(TResponse)}#{new JsonContract(options).GetFingerprint(typeof(TResponse))}";
    }

    private String GetTypeTag()
    {
        return TypeTags.GetValue(_options, CreateTypeTag);
    }

    private static Boolean IsSameJson(Byte[] expected, Byte[] actual)
    {
        return expected.AsSpan().SequenceEqual(actual);
    }

    private Byte[] Wrap(Byte[] value)
    {
        var buffer = new ArrayBufferWriter<Byte>();

        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString(TypePropertyName, GetTypeTag());
            writer.WritePropertyName(ValuePropertyName);
            writer.WriteRawValue(value, true);
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
