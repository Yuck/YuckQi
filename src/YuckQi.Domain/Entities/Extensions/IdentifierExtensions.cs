using System.Diagnostics.CodeAnalysis;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Domain.Entities.Extensions;

public static class IdentifierExtensions
{
    public static Boolean IsSet<TIdentifier>([NotNullWhen(true)] this TIdentifier? identifier) where TIdentifier : IEquatable<TIdentifier>
    {
        if (identifier is null)
            return false;
        if (identifier is IIdentifier value)
            return value.HasValue;
        if (identifier is String text)
            return text.Length > 0;

        return ! EqualityComparer<TIdentifier>.Default.Equals(identifier, default);
    }
}
