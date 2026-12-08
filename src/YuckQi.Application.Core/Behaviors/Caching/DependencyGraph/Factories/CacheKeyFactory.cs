using System.Buffers;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

public static class CacheKeyFactory
{
    public const Char EscapeCharacter = '%';

    public const Char IdentifierSeparator = ':';

    public const Char ParameterAssignment = '=';

    public const Char ParameterSeparator = ';';

    internal const Char GenerationSeparator = '#';

    private static readonly SearchValues<Char> ReservedCharacters = SearchValues.Create([EscapeCharacter, IdentifierSeparator, ParameterAssignment, ParameterSeparator, GenerationSeparator]);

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
            if (! TryDecode(key, out var resourceOnly))
                return false;

            parts = new CacheKeyParts(resourceOnly, null, ReadOnlyDictionary<String, String>.Empty);

            return true;
        }

        var segments = key[(separatorIndex + 1)..].Split(ParameterSeparator);
        if (! TryDecode(key[..separatorIndex], out var resource))
            return false;
        if (! TryDecode(segments[0], out var identifier))
            return false;
        if (! TryParseParameters(segments.AsSpan(1), out var parameters))
            return false;

        parts = new CacheKeyParts(resource, identifier, parameters);

        return true;
    }

    private static void AppendEncoded(StringBuilder builder, String text)
    {
        foreach (var character in text)
        {
            if (ReservedCharacters.Contains(character))
                builder.Append(EscapeCharacter).Append(((Int32) character).ToString("X2", CultureInfo.InvariantCulture));
            else
                builder.Append(character);
        }
    }

    private static String Build(String resource, String? identifier, IEnumerable<KeyValuePair<String, String>> parameters)
    {
        var builder = new StringBuilder();

        AppendEncoded(builder, resource);

        if (identifier is null)
            return builder.ToString();

        builder.Append(IdentifierSeparator);
        AppendEncoded(builder, identifier);

        foreach (var (name, value) in parameters)
        {
            builder.Append(ParameterSeparator);
            AppendEncoded(builder, name);
            builder.Append(ParameterAssignment);
            AppendEncoded(builder, value);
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

    private static Boolean TryDecode(String text, [NotNullWhen(true)] out String? decoded)
    {
        decoded = null;

        if (String.IsNullOrWhiteSpace(text))
            return false;

        if (text.AsSpan().IndexOfAny(ReservedCharacters) < 0)
        {
            decoded = text;

            return true;
        }

        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (character == EscapeCharacter)
            {
                if (! TryReadEscape(text, i, out character))
                    return false;

                i += 2;
            }
            else if (ReservedCharacters.Contains(character))
            {
                return false;
            }

            builder.Append(character);
        }

        decoded = builder.ToString();

        return true;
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
            if (! TryDecode(segment[..assignmentIndex], out var name))
                return false;
            if (! TryDecode(segment[(assignmentIndex + 1)..], out var value))
                return false;
            if (! parsed.TryAdd(name, value))
                return false;
        }

        parameters = parsed;

        return true;
    }

    private static Boolean TryReadEscape(String text, Int32 index, out Char character)
    {
        character = default;

        if (index + 2 >= text.Length)
            return false;

        var digits = text.AsSpan(index + 1, 2);
        if (digits.ContainsAnyInRange('a', 'f'))
            return false;
        if (! Byte.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            return false;

        character = (Char) code;

        return ReservedCharacters.Contains(character);
    }
}
