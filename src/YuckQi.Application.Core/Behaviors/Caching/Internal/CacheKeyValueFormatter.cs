using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class CacheKeyValueFormatter
{
    private const Int32 MaximumDepth = 16;
    private const String NullText = "null";

    private static readonly Type[] UnorderedCollectionDefinitions = [typeof(IDictionary<,>), typeof(IReadOnlyDictionary<,>), typeof(IReadOnlySet<>), typeof(ISet<>)];

    private readonly ConcurrentDictionary<Type, IReadOnlyList<PropertyInfo>> _properties = new ();
    private readonly ConcurrentDictionary<Type, Boolean> _sortsItems = new ();
    private readonly ConcurrentDictionary<Type, Boolean> _usesOwnText = new ();

    public String Format(Object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return Format(value, 0);
    }

    private static Boolean DeclaresOwnText(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            return false;
        if (type.IsDefined(typeof(CompilerGeneratedAttribute), false))
            return false;

        var method = type.GetMethod(nameof(ToString), BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
        if (method is null || method.DeclaringType == typeof(Object) || method.DeclaringType == typeof(ValueType))
            return false;

        return ! method.IsDefined(typeof(CompilerGeneratedAttribute), false);
    }

    private String Format(Object? value, Int32 depth)
    {
        if (depth > MaximumDepth)
            throw new ArgumentException($"A cache key value is nested more than {MaximumDepth} levels deep, or refers to itself.", nameof(value));

        return value switch
        {
            null => NullText,
            String text => text,
            DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            TimeOnly time => time.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            ITuple tuple => FormatSequence('(', Enumerable.Range(0, tuple.Length).Select(t => tuple[t]), ')', false, depth),
            IEnumerable items => FormatSequence('[', items.Cast<Object?>(), ']', _sortsItems.GetOrAdd(value.GetType(), IsUnordered), depth),
            _ when _usesOwnText.GetOrAdd(value.GetType(), DeclaresOwnText) => value.ToString() ?? String.Empty,
            _ => FormatProperties(value, depth)
        };
    }

    private String FormatElement(Object? value, Int32 depth)
    {
        return value is null ? NullText : Quote(Format(value, depth));
    }

    private String FormatProperties(Object value, Int32 depth)
    {
        var type = value.GetType();
        var properties = _properties.GetOrAdd(type, GetProperties);
        if (properties.Count == 0)
            throw new ArgumentException($"A {type.Name} value can't be part of a cache key: it has no public properties and doesn't override ToString(). Pass a value it holds, or give the type a ToString() that tells its values apart.", nameof(value));

        var members = properties.Select(t => t.Name + "=" + FormatElement(t.GetValue(value), depth + 1));

        return "{" + String.Join(",", members) + "}";
    }

    private String FormatSequence(Char open, IEnumerable<Object?> values, Char close, Boolean sort, Int32 depth)
    {
        var elements = values.Select(t => FormatElement(t, depth + 1));

        return open + String.Join(",", sort ? elements.Order(StringComparer.Ordinal) : elements) + close;
    }

    private static IReadOnlyList<PropertyInfo> GetProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(t => t.CanRead && t.GetIndexParameters().Length == 0).OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
    }

    private static Boolean IsUnordered(Type type)
    {
        return typeof(IDictionary).IsAssignableFrom(type) || type.GetInterfaces().Any(t => t.IsGenericType && UnorderedCollectionDefinitions.Contains(t.GetGenericTypeDefinition()));
    }

    private static String Quote(String text)
    {
        var builder = new StringBuilder(text.Length + 2).Append('"');

        foreach (var character in text)
        {
            if (character is '"' or '\\')
                builder.Append('\\');

            builder.Append(character);
        }

        return builder.Append('"').ToString();
    }
}
