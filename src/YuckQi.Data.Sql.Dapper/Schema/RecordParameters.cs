using System.Data;
using System.Reflection;
using Dapper;
using YuckQi.Data.Sql.Dapper.Filtering;

namespace YuckQi.Data.Sql.Dapper.Schema;

public sealed class RecordParameters<TRecord>(RecordSchema<TRecord> schema, DbTypeMap? dbTypeMap = null, ParameterNaming naming = ParameterNaming.PropertyName)
{
    private readonly DbTypeMap _dbTypeMap = dbTypeMap ?? new DbTypeMap(new Dictionary<Type, DbType>());

    public RecordSchema<TRecord> Schema => schema;

    public void AddGeneratedKeyOutput(DynamicParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var key = GetGeneratedKeyProperty();

        _dbTypeMap.AddOutput(parameters, schema.GetParameterName(key, naming), schema.GetKeyValueType(key));
    }

    public DynamicParameters ForInsert(TRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var parameters = new DynamicParameters();

        AddColumnValues(parameters, record, schema.InsertableProperties);

        return parameters;
    }

    public DynamicParameters ForKey(Object? key)
    {
        var parameters = new DynamicParameters();
        var properties = GetKeyProperties();

        if (properties.Count == 1)
        {
            AddKeyValue(parameters, properties[0], key);

            return parameters;
        }

        ArgumentNullException.ThrowIfNull(key);

        foreach (var property in properties)
            AddKeyValue(parameters, property, schema.GetKeyComponent(key, property));

        return parameters;
    }

    public DynamicParameters ForKeyOf(TRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var parameters = new DynamicParameters();

        AddKeyValues(parameters, record);

        return parameters;
    }

    public DynamicParameters ForUpdate(TRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var parameters = new DynamicParameters();

        AddColumnValues(parameters, record, schema.UpdatableProperties);
        AddKeyValues(parameters, record);

        return parameters;
    }

    public Object? GetGeneratedKeyOutput(DynamicParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        return parameters.Get<Object?>(schema.GetParameterName(GetGeneratedKeyProperty(), naming));
    }

    private void AddColumnValues(DynamicParameters parameters, TRecord record, IEnumerable<PropertyInfo> properties)
    {
        foreach (var property in properties)
        {
            if (schema.KeyProperties.Contains(property))
                AddKeyValue(parameters, property, property.GetValue(record));
            else
                _dbTypeMap.AddColumn(parameters, schema.GetParameterName(property, naming), property.PropertyType, property.GetValue(record));
        }
    }

    private void AddKeyValue(DynamicParameters parameters, PropertyInfo property, Object? value)
    {
        _dbTypeMap.Add(parameters, schema.GetParameterName(property, naming), schema.ToKeyValue(property, value));
    }

    private void AddKeyValues(DynamicParameters parameters, TRecord record)
    {
        foreach (var property in GetKeyProperties())
            AddKeyValue(parameters, property, property.GetValue(record));
    }

    private PropertyInfo GetGeneratedKeyProperty()
    {
        var key = schema.GeneratedKeyProperty;
        if (key is null)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has no generated key.");

        return key;
    }

    private IReadOnlyList<PropertyInfo> GetKeyProperties()
    {
        var properties = schema.KeyProperties;
        if (properties.Count == 0)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has no key property. Mark the key with [Key], or name it Id.");

        return properties;
    }
}
