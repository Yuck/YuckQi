using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Internal;

internal sealed class KeyValueConverter
{
    private const Int32 MaximumDepth = 8;
    private const String ValuePropertyName = "Value";

    private readonly ConcurrentDictionary<Type, PropertyInfo?> _wrappedProperties = new();

    public Object?[] GetKeyValues<TRecord>(DbContext context, Object identifier)
    {
        var key = context.Model.FindEntityType(typeof(TRecord))?.FindPrimaryKey();
        if (key is null)
            return [identifier];

        if (key.Properties.Count == 1)
            return [ToKeyValue<TRecord>(identifier, key.Properties[0].ClrType)];

        return key.Properties.Select(t => ToKeyValue<TRecord>(GetComponent<TRecord>(identifier, t.Name), t.ClrType)).ToArray();
    }

    private static Object? ChangeType(Object value, Type type)
    {
        if (type.IsInstanceOfType(value))
            return value;

        var number = value is Enum ? Convert.ChangeType(value, Enum.GetUnderlyingType(value.GetType()), CultureInfo.InvariantCulture) : value;

        if (type.IsEnum)
            return ToNumber(number, Enum.GetUnderlyingType(type)) is { } underlying ? Enum.ToObject(type, underlying) : null;
        if (IsNumeric(type))
            return ToNumber(number, type);
        if (type == typeof(Guid))
            return value is String text && Guid.TryParse(text, out var guid) ? guid : null;
        if (type == typeof(String))
            return IsNumeric(number.GetType()) || number is Guid ? Convert.ToString(number, CultureInfo.InvariantCulture) : null;

        return null;
    }

    private static PropertyInfo? FindWrappedProperty(Type type)
    {
        if (type.IsEnum || type.Namespace == nameof(System))
            return null;

        var properties = GetReadableProperties(type).Where(t => ! IsIdentifierState(t, type)).ToArray();
        if (properties.Length == 1)
            return properties[0];

        return properties.SingleOrDefault(t => t.Name == ValuePropertyName);
    }

    private static Object? GetComponent<TRecord>(Object identifier, String name)
    {
        var type = identifier.GetType();
        var matches = GetReadableProperties(type).Where(t => String.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if (matches.Length == 1)
            return matches[0].GetValue(identifier);

        throw new InvalidOperationException($"'{typeof(TRecord).Name}' has a composite primary key, so identifier type '{type.Name}' must have one public property named '{name}'.");
    }

    private static IEnumerable<PropertyInfo> GetReadableProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(t => t.CanRead && t.GetIndexParameters().Length == 0);
    }

    private static Boolean IsIdentifierState(PropertyInfo property, Type type)
    {
        return property.Name == nameof(IIdentifier.HasValue) && typeof(IIdentifier).IsAssignableFrom(type);
    }

    private static Boolean IsNumeric(Type type)
    {
        return ! type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;
    }

    private Object? ToKeyValue<TRecord>(Object? value, Type keyType)
    {
        var type = Nullable.GetUnderlyingType(keyType) ?? keyType;
        var current = value;

        for (var depth = 0; current is not null && depth <= MaximumDepth; depth++)
        {
            if (ChangeType(current, type) is { } converted)
                return converted;

            var property = _wrappedProperties.GetOrAdd(current.GetType(), FindWrappedProperty);
            if (property is null)
                throw new InvalidOperationException($"Unable to convert the identifier value '{current}' of type '{current.GetType().Name}' to the '{type.Name}' key of '{typeof(TRecord).Name}'.");

            current = property.GetValue(current);
        }

        return null;
    }

    private static Object? ToNumber(Object value, Type type)
    {
        if (value is not String && ! IsNumeric(value.GetType()))
            return null;

        try
        {
            var number = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
            var original = Convert.ChangeType(number, value.GetType(), CultureInfo.InvariantCulture);

            return value is String || original.Equals(value) ? number : null;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            return null;
        }
    }
}
