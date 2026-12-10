using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Internal;

internal sealed class IdentifierConverter
{
    private const Int32 MaximumDepth = 8;
    private const String ValuePropertyName = "Value";

    private readonly ConcurrentDictionary<Type, PropertyInfo?> _wrappedProperties = new ();

    public Boolean IsText(Type type)
    {
        return IsText(Nullable.GetUnderlyingType(type) ?? type, 0);
    }

    public Object? ToIdentifier(String id, Type type)
    {
        return ToIdentifier(id, Nullable.GetUnderlyingType(type) ?? type, 0);
    }

    public String ToText(Object identifier)
    {
        var current = identifier;

        for (var depth = 0; depth <= MaximumDepth; depth++)
        {
            if (current is String text)
                return text;

            var converter = TypeDescriptor.GetConverter(current.GetType());
            if (converter.CanConvertFrom(typeof(String)))
                return converter.ConvertToInvariantString(current) ?? throw new InvalidOperationException("Identifier string representation cannot be null.");

            var property = GetWrappedProperty(current.GetType());
            if (property is null)
                break;

            current = property.GetValue(current) ?? throw new InvalidOperationException("Identifier string representation cannot be null.");
        }

        throw new InvalidOperationException($"Identifier type '{identifier.GetType().Name}' cannot be converted to a document id. Give it a TypeConverter that converts to and from String, or a single public property of a type that has one.");
    }

    private static PropertyInfo? FindWrappedProperty(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(t => t.CanRead && t.GetIndexParameters().Length == 0 && ! IsIdentifierState(t, type)).ToArray();
        if (properties.Length == 1)
            return properties[0];

        return properties.SingleOrDefault(t => t.Name == ValuePropertyName);
    }

    private PropertyInfo? GetWrappedProperty(Type type)
    {
        return _wrappedProperties.GetOrAdd(type, FindWrappedProperty);
    }

    private static Boolean IsIdentifierState(PropertyInfo property, Type type)
    {
        return property.Name == nameof(IIdentifier.HasValue) && typeof(IIdentifier).IsAssignableFrom(type);
    }

    private Boolean IsText(Type type, Int32 depth)
    {
        if (type == typeof(String))
            return true;
        if (TypeDescriptor.GetConverter(type).CanConvertFrom(typeof(String)))
            return false;

        var property = depth < MaximumDepth ? GetWrappedProperty(type) : null;

        return property is not null && IsText(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, depth + 1);
    }

    private Object? ToIdentifier(String id, Type type, Int32 depth)
    {
        if (type == typeof(String))
            return id;

        var converter = TypeDescriptor.GetConverter(type);
        if (converter.CanConvertFrom(typeof(String)))
            return converter.ConvertFromInvariantString(id);

        var property = depth < MaximumDepth ? GetWrappedProperty(type) : null;
        var constructor = property is null ? null : type.GetConstructor([property.PropertyType]);
        if (property is null || constructor is null)
            return null;

        var value = ToIdentifier(id, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, depth + 1);
        if (value is null)
            return null;

        return constructor.Invoke([value]);
    }
}
