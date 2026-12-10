using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Domain.Validation;

public record ResultMessage
{
    private readonly String _message;

    [return: NotNullIfNotNull(nameof(message))]
    public static implicit operator ResultMessage?(String? message) => message is null ? null : new ResultMessage(message);

    [return: NotNullIfNotNull(nameof(message))]
    public static implicit operator String?(ResultMessage? message) => message?._message;

    public ResultMessage() : this(String.Empty) { }

    public ResultMessage(String message)
    {
        ArgumentNullException.ThrowIfNull(message);

        _message = message;
    }

    public static ResultMessage NotFound<T, TIdentifier>(TIdentifier identifier, String? message = null) where TIdentifier : IEquatable<TIdentifier> => new (message ?? $"'{GetDisplayName(typeof(T))}' '{identifier}' could not be found.");

    public override String ToString() => _message;

    private static String GetDisplayName(Type type)
    {
        if (type.IsArray && type.GetElementType() is { } elementType)
            return $"{GetDisplayName(elementType)}[]";

        var arityIndex = type.Name.IndexOf('`');
        if (arityIndex < 0)
            return type.Name;

        var arguments = type.GetGenericArguments().Select(GetDisplayName);

        return $"{type.Name[..arityIndex]}<{String.Join(", ", arguments)}>";
    }
}
