using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using Dapper;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Internal;

internal sealed class KeyValueConverter
{
    private const Int32 MaximumDepth = 8;
    private const String ValuePropertyName = "Value";

    private static readonly HashSet<Type> ScalarTypes =
    [
        typeof(Byte[]),
        typeof(DateOnly),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(Decimal),
        typeof(Guid),
        typeof(String),
        typeof(TimeOnly),
        typeof(TimeSpan)
    ];

    private readonly ConcurrentDictionary<Type, PropertyInfo?> _wrappedProperties = new();

    public PropertyInfo? FindProperty(Type type, String name)
    {
        var matches = GetReadableProperties(type).Where(t => String.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();

        return matches.Length == 1 ? matches[0] : null;
    }

    public Type GetWrappedType(Type type)
    {
        var current = Nullable.GetUnderlyingType(type) ?? type;

        for (var depth = 0; depth < MaximumDepth && ! IsScalar(current) && ! SqlMapper.HasTypeHandler(current); depth++)
        {
            var property = GetWrappedProperty(current);
            if (property is null)
                return current;

            current = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        }

        return current;
    }

    public Object? ToScalar(Object value)
    {
        var current = value;

        for (var depth = 0; ! IsScalar(current.GetType()); depth++)
        {
            var property = depth < MaximumDepth ? GetWrappedProperty(current.GetType()) : null;
            var next = property?.GetValue(current);
            if (next is null)
                return null;

            current = next;
        }

        return current;
    }

    public Object? Unwrap(Object? value, Type keyType, Func<Type, String> describeFailure)
    {
        var current = value;

        for (var depth = 0; current is not null && ! IsBindable(current.GetType(), keyType); depth++)
        {
            var type = current.GetType();
            var property = depth < MaximumDepth ? GetWrappedProperty(type) : null;
            if (property is null)
                throw new InvalidOperationException(describeFailure(type));

            current = property.GetValue(current);
        }

        return current;
    }

    public Object? Wrap(Object scalar, Type targetType)
    {
        return Wrap(scalar, targetType, 0);
    }

    private static Object? ConvertScalar(Object value, Type type)
    {
        if (type == typeof(Guid))
        {
            return value switch
            {
                Byte[] { Length: 16 } bytes => new Guid(bytes),
                String text when Guid.TryParse(text, out var guid) => guid,
                _ => null
            };
        }

        if (type.IsEnum)
        {
            var number = ConvertScalar(value, Enum.GetUnderlyingType(type));

            return number is null ? null : Enum.ToObject(type, number);
        }

        if (value is not IConvertible || ! typeof(IConvertible).IsAssignableFrom(type))
            return null;

        try
        {
            return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            return null;
        }
    }

    private static PropertyInfo? FindWrappedProperty(Type type)
    {
        var properties = GetReadableProperties(type).Where(t => ! IsIdentifierState(t, type)).ToArray();
        if (properties.Length == 1)
            return properties[0];

        return properties.SingleOrDefault(t => String.Equals(t.Name, ValuePropertyName, StringComparison.Ordinal));
    }

    private static PropertyInfo[] GetReadableProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(t => t.CanRead && t.GetIndexParameters().Length == 0).ToArray();
    }

    private PropertyInfo? GetWrappedProperty(Type type)
    {
        return _wrappedProperties.GetOrAdd(type, FindWrappedProperty);
    }

    private Boolean IsBindable(Type type, Type keyType)
    {
        var underlyingKeyType = Nullable.GetUnderlyingType(keyType) ?? keyType;

        if (IsScalar(type) || SqlMapper.HasTypeHandler(type))
            return true;

        return underlyingKeyType.IsAssignableFrom(type) && GetWrappedProperty(underlyingKeyType) is null;
    }

    private static Boolean IsIdentifierState(PropertyInfo property, Type type)
    {
        return property.Name == nameof(IIdentifier.HasValue) && typeof(IIdentifier).IsAssignableFrom(type);
    }

    private static Boolean IsScalar(Type type)
    {
        return type.IsPrimitive || type.IsEnum || ScalarTypes.Contains(type);
    }

    private Object? Wrap(Object value, Type targetType, Int32 depth)
    {
        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (type.IsInstanceOfType(value))
            return value;
        if (IsScalar(type))
            return ConvertScalar(value, type);
        if (depth >= MaximumDepth)
            return null;

        var property = GetWrappedProperty(type);
        var constructor = property is null ? null : type.GetConstructor([property.PropertyType]);
        if (property is null || constructor is null)
            return null;

        var inner = Wrap(value, property.PropertyType, depth + 1);
        if (inner is null)
            return null;

        return constructor.Invoke([inner]);
    }
}
