using System.Reflection;
using YuckQi.Data.Sql.Dapper.Internal;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Schema;

public sealed class RecordSchema<TRecord>
{
    private const String OrdinalParameterPrefix = "c";

    private static readonly HashSet<Type> GeneratedKeyTypes = [typeof(Int16), typeof(Int32), typeof(Int64), typeof(UInt16), typeof(UInt32), typeof(UInt64)];

    private readonly PropertyInfo? _assignableKey;
    private readonly HashSet<String> _constructorParameterNames;
    private readonly KeyValueConverter _converter = new();
    private readonly PropertyInfo? _entityIdentifier;
    private readonly PropertyInfo[] _keys;
    private readonly MappedColumn[] _mappedColumns;
    private readonly PropertyInfo[] _mappedProperties;

    public static RecordSchema<TRecord> Default { get; } = new();

    public PropertyInfo? GeneratedKeyProperty { get; }

    public IReadOnlyList<PropertyInfo> InsertableProperties { get; }

    public IReadOnlyList<PropertyInfo> KeyProperties => _keys;

    public String? SchemaName { get; }

    public IReadOnlyList<PropertyInfo> SelectableProperties { get; }

    public String TableName { get; }

    public IReadOnlyList<PropertyInfo> UpdatableProperties { get; }

    private RecordSchema()
    {
        var table = FindAttribute(typeof(TRecord), typeof(TableAttribute));
        var publicProperties = typeof(TRecord).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        _constructorParameterNames = GetConstructorParameterNames();
        _entityIdentifier = FindEntityIdentifier(publicProperties);

        var hasDeclaredKey = publicProperties.Any(IsDeclaredKey);

        _mappedProperties = publicProperties.Where(t => IsMapped(t, hasDeclaredKey)).ToArray();
        _mappedColumns = _mappedProperties.Select(t => new MappedColumn(t, GetColumnName(t))).ToArray();
        _keys = GetKeyProperties();

        GeneratedKeyProperty = GetGeneratedKey();

        _assignableKey = GetAssignableKey();

        InsertableProperties = _mappedProperties.Where(t => t != GeneratedKeyProperty && ! IsAttributeDefined(t, typeof(IgnoreInsertAttribute)) && IsWritable(t)).ToArray();
        SchemaName = NullIfBlank(GetAttributeText(table, nameof(TableAttribute.Schema)));
        SelectableProperties = _mappedProperties.Where(t => ! IsAttributeDefined(t, typeof(IgnoreSelectAttribute))).ToArray();
        TableName = NullIfBlank(GetAttributeText(table, nameof(TableAttribute.Name))) ?? typeof(TRecord).Name;
        UpdatableProperties = _mappedProperties.Where(t => ! _keys.Contains(t) && ! IsAttributeDefined(t, typeof(IgnoreUpdateAttribute)) && IsWritable(t)).ToArray();
    }

    public String GetColumnName(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var column = FindAttribute(property, typeof(ColumnAttribute));

        return NullIfBlank(GetAttributeText(column, nameof(ColumnAttribute.Name))) ?? property.Name;
    }

    public String GetColumnName(String fieldName)
    {
        return GetColumnName(GetProperty(fieldName));
    }

    public Type GetKeyValueType(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return _converter.GetWrappedType(property.PropertyType);
    }

    public String GetParameterName(PropertyInfo property, ParameterNaming naming)
    {
        ArgumentNullException.ThrowIfNull(property);

        if (naming == ParameterNaming.PropertyName)
            return property.Name;

        var ordinal = Array.IndexOf(_mappedProperties, property);
        if (ordinal < 0)
            throw new ArgumentException($"{property.Name} is not a mapped property of {typeof(TRecord).Name}.", nameof(property));

        return $"{OrdinalParameterPrefix}{ordinal}";
    }

    public PropertyInfo GetProperty(String fieldName)
    {
        ArgumentNullException.ThrowIfNull(fieldName);

        var byPropertyName = FindSingle(t => String.Equals(t.Property.Name, fieldName, StringComparison.Ordinal));
        if (byPropertyName is not null)
            return byPropertyName;

        var byColumnName = FindSingle(t => String.Equals(t.Column, fieldName, StringComparison.Ordinal));
        if (byColumnName is not null)
            return byColumnName;

        var byPropertyNameIgnoringCase = FindSingle(t => String.Equals(t.Property.Name, fieldName, StringComparison.OrdinalIgnoreCase));
        if (byPropertyNameIgnoringCase is not null)
            return byPropertyNameIgnoringCase;

        var byColumnNameIgnoringCase = FindSingle(t => String.Equals(t.Column, fieldName, StringComparison.OrdinalIgnoreCase));
        if (byColumnNameIgnoringCase is not null)
            return byColumnNameIgnoringCase;

        throw new ArgumentException($"'{fieldName}' does not identify exactly one mapped property or column of {typeof(TRecord).Name}.", nameof(fieldName));
    }

    public Boolean IsNullable(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);

        if (IsRequired(property))
            return false;
        if (property.PropertyType.IsValueType)
            return Nullable.GetUnderlyingType(property.PropertyType) is not null;

        return new NullabilityInfoContext().Create(property).ReadState != NullabilityState.NotNull;
    }

    public Boolean IsRequired(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return _keys.Contains(property) || IsAttributeDefined(property, typeof(RequiredAttribute));
    }

    internal Object? AssignKey(TRecord record, Boolean allowsDefault)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (_assignableKey is null || ! IsUnassigned(_assignableKey.GetValue(record), allowsDefault))
            return null;

        var key = _converter.Wrap(Guid.CreateVersion7(), _assignableKey.PropertyType);
        if (key is null)
            return null;

        _assignableKey.SetValue(record, key);

        return key;
    }

    internal Object? GetKeyComponent(Object key, PropertyInfo property)
    {
        var source = _converter.FindProperty(key.GetType(), property.Name);
        if (source is null)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has a composite key ({String.Join(", ", _keys.Select(t => t.Name))}), so its key value must have one public property for each key property; {key.GetType().Name} has none named {property.Name}.");

        return source.GetValue(key);
    }

    internal TIdentifier? ToIdentifier<TIdentifier>(Object? generatedKey)
    {
        if (generatedKey is null or DBNull)
            return default;

        var scalar = _converter.ToScalar(generatedKey);
        if (scalar is null)
            throw new InvalidOperationException(DescribeGeneratedKeyFailure<TIdentifier>(generatedKey.GetType()));

        var identifier = _converter.Wrap(scalar, typeof(TIdentifier));
        if (identifier is null)
            throw new InvalidOperationException(DescribeGeneratedKeyFailure<TIdentifier>(scalar.GetType()));

        return (TIdentifier) identifier;
    }

    internal Object? ToKeyValue(PropertyInfo property, Object? value)
    {
        return _converter.Unwrap(value, property.PropertyType, t => $"Unable to bind a {t.Name} to the key property {property.Name} ({property.PropertyType.Name}) of {typeof(TRecord).Name}. Give {t.Name} a single public property, or one named Value, that holds the key; register a Dapper type handler for {t.Name}; or, for get-by-identifier, pass an identifier converter to the retrieval handler.");
    }

    private static String DescribeGeneratedKeyFailure<TIdentifier>(Type type)
    {
        return $"Unable to convert the generated key ({type.Name}) returned for {typeof(TRecord).Name} to {typeof(TIdentifier).Name}. Give {typeof(TIdentifier).Name} a single public property, or one named Value, that holds the key, and a public constructor that takes it.";
    }

    private static Attribute? FindAttribute(MemberInfo member, Type preferred)
    {
        return GetMatchingAttributes(member, preferred).OrderBy(t => t.GetType() == preferred ? 0 : 1).ThenBy(t => t.GetType().FullName, StringComparer.Ordinal).FirstOrDefault();
    }

    private static PropertyInfo? FindEntityIdentifier(PropertyInfo[] properties)
    {
        var entity = typeof(TRecord).GetInterfaces().FirstOrDefault(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IDomainEntity<>));
        if (entity is null)
            return null;

        var identifierType = entity.GetGenericArguments()[0];

        return properties.SingleOrDefault(t => t.Name == nameof(IDomainEntity<Int32>.Identifier) && t.PropertyType == identifierType);
    }

    private PropertyInfo? FindSingle(Func<MappedColumn, Boolean> predicate)
    {
        var matches = _mappedColumns.Where(predicate).Take(2).ToArray();

        return matches.Length == 1 ? matches[0].Property : null;
    }

    private PropertyInfo? GetAssignableKey()
    {
        if (_keys.Length != 1 || GeneratedKeyProperty is not null)
            return null;

        var key = _keys[0];
        if (key.SetMethod is null || ! IsWritable(key))
            return null;

        return GetKeyValueType(key) == typeof(Guid) ? key : null;
    }

    private static Boolean? GetAttributeBoolean(Attribute? attribute, String propertyName)
    {
        return attribute?.GetType().GetProperty(propertyName)?.GetValue(attribute) as Boolean?;
    }

    private static String? GetAttributeText(Attribute? attribute, String propertyName)
    {
        return attribute?.GetType().GetProperty(propertyName)?.GetValue(attribute) as String;
    }

    private static HashSet<String> GetConstructorParameterNames()
    {
        var constructors = typeof(TRecord).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var names = constructors.SelectMany(t => t.GetParameters()).Select(t => t.Name).OfType<String>();

        return names.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private PropertyInfo? GetGeneratedKey()
    {
        if (_keys.Length != 1)
            return null;

        var key = _keys[0];
        if (IsAttributeDefined(key, typeof(IgnoreInsertAttribute)) || ! IsWritable(key))
            return key;
        if (IsAttributeDefined(key, typeof(RequiredAttribute)) || IsAttributeDefined(typeof(TRecord), typeof(RequiredAttribute)))
            return null;

        return GeneratedKeyTypes.Contains(GetKeyValueType(key)) ? key : null;
    }

    private PropertyInfo[] GetKeyProperties()
    {
        var keyed = _mappedProperties.Where(t => IsAttributeDefined(t, typeof(KeyAttribute))).ToArray();
        if (keyed.Length != 0)
            return keyed;

        var named = _mappedProperties.Where(t => String.Equals(t.Name, "Id", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (named.Length != 0)
            return named;

        return _mappedProperties.Where(t => t == _entityIdentifier).ToArray();
    }

    private static IEnumerable<Attribute> GetMatchingAttributes(MemberInfo member, Type preferred)
    {
        return Attribute.GetCustomAttributes(member, true).Where(t => t.GetType().Name == preferred.Name);
    }

    private static Boolean HasAutoPropertyBackingField(PropertyInfo property)
    {
        return property.DeclaringType?.GetField($"<{property.Name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic) is not null;
    }

    private static Boolean IsAttributeDefined(MemberInfo member, Type preferred)
    {
        return GetMatchingAttributes(member, preferred).Any();
    }

    private Boolean IsDeclaredKey(PropertyInfo property)
    {
        if (property == _entityIdentifier || ! IsMapped(property, false))
            return false;

        return IsAttributeDefined(property, typeof(KeyAttribute)) || String.Equals(property.Name, "Id", StringComparison.OrdinalIgnoreCase);
    }

    private Boolean IsMapped(PropertyInfo property, Boolean hasDeclaredKey)
    {
        if (! property.CanRead || property.GetIndexParameters().Length != 0)
            return false;

        if (IsAttributeDefined(property, typeof(NotMappedAttribute)))
            return false;
        if (property == _entityIdentifier && hasDeclaredKey)
            return false;

        return property.CanWrite || HasAutoPropertyBackingField(property) || _constructorParameterNames.Contains(property.Name);
    }

    private Boolean IsUnassigned(Object? value, Boolean allowsDefault)
    {
        if (value is null)
            return true;

        return _converter.ToScalar(value) switch
        {
            null => true,
            Guid guid => guid == Guid.Empty && ! allowsDefault,
            _ => false
        };
    }

    private static Boolean IsWritable(PropertyInfo property)
    {
        var readOnly = FindAttribute(property, typeof(ReadOnlyAttribute));
        if (GetAttributeBoolean(readOnly, nameof(ReadOnlyAttribute.IsReadOnly)) is true)
            return false;

        var editable = FindAttribute(property, typeof(EditableAttribute));
        if (GetAttributeBoolean(editable, nameof(EditableAttribute.AllowEdit)) is false)
            return false;

        return true;
    }

    private static String? NullIfBlank(String? value)
    {
        return String.IsNullOrWhiteSpace(value) ? null : value;
    }
}
