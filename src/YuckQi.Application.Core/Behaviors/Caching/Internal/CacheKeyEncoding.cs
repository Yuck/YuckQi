using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal static class CacheKeyEncoding
{
    private static readonly SearchValues<Char> ReservedCharacters = SearchValues.Create([CacheKeyFactory.EscapeCharacter, CacheKeyFactory.IdentifierSeparator, CacheKeyFactory.ParameterAssignment, CacheKeyFactory.ParameterSeparator, CacheKeyFactory.GenerationSeparator]);

    public static void Append(StringBuilder builder, String text)
    {
        foreach (var character in text)
        {
            if (ReservedCharacters.Contains(character))
                builder.Append(CacheKeyFactory.EscapeCharacter).Append(((Int32) character).ToString("X2", CultureInfo.InvariantCulture));
            else
                builder.Append(character);
        }
    }

    public static Boolean TryDecode(String text, [NotNullWhen(true)] out String? decoded)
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
            if (character == CacheKeyFactory.EscapeCharacter)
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

    private static Boolean TryReadEscape(String text, Int32 index, out Char character)
    {
        character = default;

        if (index + 2 >= text.Length)
            return false;
        if (! Byte.TryParse(text.AsSpan(index + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            return false;

        character = (Char) code;

        return ReservedCharacters.Contains(character);
    }
}
