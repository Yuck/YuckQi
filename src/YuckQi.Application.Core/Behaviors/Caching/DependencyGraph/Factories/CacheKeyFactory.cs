using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using YuckQi.Application.Core.Behaviors.Caching.Internal;

namespace YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

public static class CacheKeyFactory
{
    public const Char EscapeCharacter = '%';

    public const Char IdentifierSeparator = ':';

    public const Char ParameterAssignment = '=';

    public const Char ParameterSeparator = ';';

    internal const Char GenerationSeparator = '#';

    public static CacheKey Create(String resource)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        return new CacheKey(Build(resource, null, []));
    }

    public static CacheKey Create(String resource, Object identifier)
    {
        return Create(resource, identifier, []);
    }

    public static CacheKey Create(String resource, Object identifier, params (String Name, Object Value)[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentNullException.ThrowIfNull(identifier);
        ArgumentNullException.ThrowIfNull(parameters);

        var identifierText = Format(identifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(identifierText, nameof(identifier));

        var sorted = new SortedDictionary<String, String>(StringComparer.Ordinal);
        foreach (var (name, value) in parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(parameters));
            ArgumentNullException.ThrowIfNull(value, nameof(parameters));

            var valueText = Format(value);
            ArgumentException.ThrowIfNullOrWhiteSpace(valueText, nameof(parameters));

            if (! sorted.TryAdd(name, valueText))
                throw new ArgumentException($"Parameter '{name}' is specified more than once.", nameof(parameters));
        }

        return new CacheKey(Build(resource, identifierText, sorted));
    }

    public static Boolean TryParse(CacheKey key, [NotNullWhen(true)] out CacheKeyParts? parts)
    {
        return TryParse((String) key, out parts);
    }

    public static Boolean TryParse(String? key, [NotNullWhen(true)] out CacheKeyParts? parts)
    {
        parts = null;

        if (String.IsNullOrWhiteSpace(key))
            return false;

        var separatorIndex = key.IndexOf(IdentifierSeparator);
        if (separatorIndex < 0)
        {
            if (! CacheKeyEncoding.TryDecode(key, out var resourceOnly))
                return false;

            parts = new CacheKeyParts(resourceOnly, null, ReadOnlyDictionary<String, String>.Empty);

            return true;
        }

        var segments = key[(separatorIndex + 1)..].Split(ParameterSeparator);
        if (! CacheKeyEncoding.TryDecode(key[..separatorIndex], out var resource))
            return false;
        if (! CacheKeyEncoding.TryDecode(segments[0], out var identifier))
            return false;
        if (! TryParseParameters(segments.AsSpan(1), out var parameters))
            return false;

        parts = new CacheKeyParts(resource, identifier, parameters);

        return true;
    }

    private static String Build(String resource, String? identifier, IEnumerable<KeyValuePair<String, String>> parameters)
    {
        var builder = new StringBuilder();

        CacheKeyEncoding.Append(builder, resource);

        if (identifier is null)
            return builder.ToString();

        builder.Append(IdentifierSeparator);
        CacheKeyEncoding.Append(builder, identifier);

        foreach (var (name, value) in parameters)
        {
            builder.Append(ParameterSeparator);
            CacheKeyEncoding.Append(builder, name);
            builder.Append(ParameterAssignment);
            CacheKeyEncoding.Append(builder, value);
        }

        return builder.ToString();
    }

    private static String Format(Object value)
    {
        return value switch
        {
            DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            String text => text,
            TimeOnly time => time.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? String.Empty
        };
    }

    private static Boolean TryParseParameters(ReadOnlySpan<String> segments, [NotNullWhen(true)] out IReadOnlyDictionary<String, String>? parameters)
    {
        parameters = null;

        if (segments.IsEmpty)
        {
            parameters = ReadOnlyDictionary<String, String>.Empty;

            return true;
        }

        var parsed = new Dictionary<String, String>(StringComparer.Ordinal);
        foreach (var segment in segments)
        {
            var assignmentIndex = segment.IndexOf(ParameterAssignment);
            if (assignmentIndex < 0)
                return false;
            if (! CacheKeyEncoding.TryDecode(segment[..assignmentIndex], out var name))
                return false;
            if (! CacheKeyEncoding.TryDecode(segment[(assignmentIndex + 1)..], out var value))
                return false;
            if (! parsed.TryAdd(name, value))
                return false;
        }

        parameters = parsed;

        return true;
    }
}
