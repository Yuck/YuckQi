using System.Collections;
using System.Reflection;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;

namespace YuckQi.Data.DocumentDb.DynamoDb.Internal;

internal sealed class AttributePathResolver(Type documentType, IReadOnlyCollection<String> keys, IReadOnlyDictionary<Type, IPropertyConverter> converters, Boolean allowUnmappedFields)
{
    private const String DiscriminatorPrefix = "$";
    private const Int32 MaximumDepth = 8;
    private const Char Separator = '.';

    private readonly Boolean _ignoresCase = documentType.GetCustomAttribute<DynamoDBTableAttribute>(true) is { } table && table.AttributeCasing != CaseMode.Unset;

    public AttributePath Resolve(String fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);

        var names = new List<String>();
        var property = default(PropertyInfo?);
        var type = keys.Contains(fieldName) && FindProperty(documentType, fieldName, 0) is null ? null : documentType;

        foreach (var segment in fieldName.Split(Separator))
        {
            property = type is null ? null : FindProperty(type, segment, 0);

            if (property is null && type is not null && ! AcceptsName(type, segment))
                throw new ArgumentException($"'{fieldName}' is not a field of document type '{documentType.Name}'. Use the name of a property it stores, or allow unmapped fields in the handler's options.", nameof(fieldName));

            names.Add(property is null ? segment : GetAttributeName(property) ?? GetPropertyName(property, segment));
            type = GetNestedType(property);
        }

        return new AttributePath(names, property);
    }

    private Boolean AcceptsName(Type type, String name)
    {
        if (allowUnmappedFields || name.StartsWith(DiscriminatorPrefix, StringComparison.Ordinal))
            return true;
        if (type == typeof(Object) || type.IsAbstract || typeof(IDictionary).IsAssignableFrom(type) || typeof(DynamoDBEntry).IsAssignableFrom(type))
            return true;

        return type.GetField(name, BindingFlags.Public | BindingFlags.Instance) is not null;
    }

    private PropertyInfo? FindProperty(Type type, String name, Int32 depth)
    {
        if (depth > MaximumDepth)
            return null;

        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(t => t.GetIndexParameters().Length == 0 && ! t.IsDefined(typeof(DynamoDBIgnoreAttribute), true)).ToList();
        var comparison = _ignoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var property = properties.FirstOrDefault(t => t.Name == name) ?? properties.FirstOrDefault(t => GetAttributeName(t) == name) ?? properties.FirstOrDefault(t => String.Equals(t.Name, name, comparison));
        if (property is not null)
            return property;

        var flattened = properties.Where(t => t.IsDefined(typeof(DynamoDBFlattenAttribute), true)).Select(t => t.PropertyType);
        var derived = type.GetCustomAttributes<DynamoDBPolymorphicTypeAttribute>(false).Select(t => t.DerivedType).Where(t => t != type);

        return flattened.Concat(derived).Select(t => FindProperty(t, name, depth + 1)).FirstOrDefault(t => t is not null);
    }

    private static String? GetAttributeName(PropertyInfo property)
    {
        return property.GetCustomAttributes<DynamoDBRenamableAttribute>(true).Select(t => t.AttributeName).FirstOrDefault(t => ! String.IsNullOrEmpty(t));
    }

    private Type? GetNestedType(PropertyInfo? property)
    {
        if (property is null || property.IsDefined(typeof(DynamoDBPolymorphicTypeAttribute), true))
            return null;
        if (property.GetCustomAttributes<DynamoDBPropertyAttribute>(true).Any(t => t.Converter is not null))
            return null;

        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        return converters.ContainsKey(type) ? null : type;
    }

    private String GetPropertyName(PropertyInfo property, String segment)
    {
        return _ignoresCase ? segment : property.Name;
    }
}
