using System.Data;
using System.Reflection;
using System.Text;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;

namespace YuckQi.Data.Sql.Dapper.PostgreSql;

public class SqlGenerator<TRecord>(IdentifierCasing casing = IdentifierCasing.Preserve) : ISqlGenerator<TRecord>
{
    private const Int32 MaximumNameBytes = 63;

    private static readonly DbTypeMap DefaultDbTypeMap = new(new Dictionary<Type, DbType>
    {
        { typeof(Boolean), DbType.Boolean },
        { typeof(Byte), DbType.Byte },
        { typeof(Byte[]), DbType.Binary },
        { typeof(DateOnly), DbType.Date },
        { typeof(DateTimeOffset), DbType.DateTimeOffset },
        { typeof(Decimal), DbType.Decimal },
        { typeof(Double), DbType.Double },
        { typeof(Guid), DbType.Guid },
        { typeof(Int16), DbType.Int16 },
        { typeof(Int32), DbType.Int32 },
        { typeof(Int64), DbType.Int64 },
        { typeof(SByte), DbType.Int16 },
        { typeof(Single), DbType.Single },
        { typeof(String), DbType.AnsiString },
        { typeof(TimeOnly), DbType.Time },
        { typeof(UInt16), DbType.Int32 },
        { typeof(UInt32), DbType.Int64 },
        { typeof(UInt64), DbType.Int64 }
    }) { ConvertsOffsetsToUtc = true };

    private static readonly FilterParameterNames ParameterNames = new();
    private readonly RecordSchema<TRecord> _schema = GetSchema();

    public AffectedRowsRetrieval AffectedRowsRetrieval => AffectedRowsRetrieval.CommandResult;

    public DbTypeMap DbTypeMap => DefaultDbTypeMap;

    public GeneratedKeyRetrieval GeneratedKeyRetrieval => GeneratedKeyRetrieval.Scalar;

    public Int32? ParameterLimit => null;

    public ParameterNaming ParameterNaming => ParameterNaming.PropertyName;

    public String GenerateCountQuery(IReadOnlyCollection<FilterCriteria> parameters)
    {
        var select = "select count(*)";
        var from = BuildFromSql();
        var where = BuildWhereSql(parameters);
        var sql = $"{CombineSql(select, from, where)};";

        return sql;
    }

    public String GenerateDeleteCommand()
    {
        var delete = $"delete {BuildFromSql()}";
        var where = BuildKeyWhereSql();
        var sql = $"{CombineSql(delete, where)};";

        return sql;
    }

    public String GenerateGetByKeyQuery()
    {
        var columns = BuildColumnsSql();

        var select = $"select {columns}";
        var from = BuildFromSql();
        var where = BuildKeyWhereSql();
        var sql = $"{CombineSql(select, from, where)};";

        return sql;
    }

    public String GenerateGetQuery(IReadOnlyCollection<FilterCriteria>? parameters)
    {
        var columns = BuildColumnsSql();

        var select = $"select {columns}";
        var from = BuildFromSql();
        var where = BuildWhereSql(parameters);
        var sql = $"{CombineSql(select, from, where)};";

        return sql;
    }

    public String GenerateInsertCommand()
    {
        var properties = _schema.InsertableProperties;
        if (properties.Count == 0)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has no insertable properties.");

        var key = _schema.GeneratedKeyProperty;

        var columns = String.Join(", ", properties.Select(BuildColumnSql));
        var parameters = String.Join(", ", properties.Select(t => BuildParameterSql(_schema.GetParameterName(t, ParameterNaming))));

        var insert = $"insert into {BuildTableSql()} ({columns})";
        var values = $"values ({parameters})";
        var returning = key is null ? String.Empty : $"returning {BuildColumnSql(key)}";
        var sql = $"{CombineSql(insert, values, returning)};";

        return sql;
    }

    public String GenerateSearchQuery(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort)
    {
        var columns = BuildColumnsSql();

        var select = $"select {columns}";
        var from = BuildFromSql();
        var where = BuildWhereSql(parameters);
        var order = BuildOrderSql(sort);
        var limit = $"limit {page.PageSize} offset {page.GetOffset()}";
        var sql = $"{CombineSql(select, from, where, order, limit)};";

        return sql;
    }

    public String GenerateUpdateCommand()
    {
        var properties = _schema.UpdatableProperties;
        if (properties.Count == 0)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has no updatable properties besides its key.");

        var assignments = String.Join(", ", properties.Select(t => $"{BuildColumnSql(t)} = {BuildParameterSql(_schema.GetParameterName(t, ParameterNaming))}"));

        var update = $"update {BuildTableSql()}";
        var set = $"set {assignments}";
        var where = BuildKeyWhereSql();
        var sql = $"{CombineSql(update, set, where)};";

        return sql;
    }

    private String BuildColumnSql(PropertyInfo property)
    {
        return QuoteIdentifier(_schema.GetColumnName(property));
    }

    private String BuildColumnSql(String fieldName)
    {
        return BuildColumnSql(_schema.GetProperty(fieldName));
    }

    private String BuildColumnsSql()
    {
        var columns = String.Join(", ", _schema.SelectableProperties.Select(t =>
        {
            var column = _schema.GetColumnName(t);

            return column == t.Name
                       ? QuoteIdentifier(t.Name)
                       : $"{QuoteIdentifier(column)} {Quote(t.Name)}";
        }));

        return columns;
    }

    private static String BuildComparison(Object? value, FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.Contains => "ilike",
            FilterOperation.Equal => value is not null ? "=" : "is",
            FilterOperation.GreaterThan => ">",
            FilterOperation.GreaterThanOrEqual => ">=",
            FilterOperation.LessThan => "<",
            FilterOperation.LessThanOrEqual => "<=",
            FilterOperation.NotEqual => value is not null ? "!=" : "is not",
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }

    private String BuildFilterSql(FilterCriteria criteria, Int32 index)
    {
        var column = BuildColumnSql(criteria.FieldName);

        if (criteria is { Operation: FilterOperation.Contains, Value: null })
            throw new ArgumentException($"{nameof(criteria.Value)} is required for {nameof(FilterOperation.Contains)}.");

        if (criteria.Operation == FilterOperation.In)
            return BuildInSql(column, criteria.GetInValues(), index);

        var comparison = BuildComparison(criteria.Value, criteria.Operation);
        var parameter = criteria.Value is not null ? BuildParameterSql(ParameterNames.ForCriterion(index)) : "null";

        if (criteria.Operation == FilterOperation.Contains)
            return $"(cast({column} as text) {comparison} {parameter} escape '\\')";

        if (criteria is { Operation: FilterOperation.NotEqual, Value: not null } && ! _schema.IsRequired(_schema.GetProperty(criteria.FieldName)))
            return $"({column} {comparison} {parameter} or {column} is null)";

        return $"({column} {comparison} {parameter})";
    }

    private String BuildFromSql()
    {
        return $"from {BuildTableSql()}";
    }

    private static String BuildInSql(String column, IReadOnlyList<Object?> values, Int32 index)
    {
        var parameters = values.Select((value, i) => value is not null ? BuildParameterSql(ParameterNames.ForElement(index, i)) : null).OfType<String>().ToArray();
        var set = parameters.Length != 0 ? String.Join(",", parameters) : "null";

        if (parameters.Length == values.Count)
            return $"({column} in ({set}))";

        if (parameters.Length == 0)
            return $"({column} is null)";

        return $"({column} in ({set}) or {column} is null)";
    }

    private String BuildKeyWhereSql()
    {
        var keys = _schema.KeyProperties;
        if (keys.Count == 0)
            throw new InvalidOperationException($"{typeof(TRecord).Name} has no key property. Mark the key with [Key], or name it Id.");

        var filter = String.Join(" and ", keys.Select(t => $"({BuildColumnSql(t)} = {BuildParameterSql(_schema.GetParameterName(t, ParameterNaming))})"));

        return $"where {filter}";
    }

    private String BuildOrderSql(IReadOnlyCollection<SortCriteria> sort)
    {
        var sorted = sort.Select(t => _schema.GetProperty(t.Expression)).ToHashSet();
        var keys = _schema.KeyProperties.Where(t => ! sorted.Contains(t)).Select(BuildColumnSql);
        var columns = String.Join(", ", sort.Select(BuildSortSql).Concat(keys));
        if (String.IsNullOrWhiteSpace(columns))
            return String.Empty;

        return $"order by {columns}";
    }

    private static String BuildParameterSql(String name)
    {
        return $"@{name}";
    }

    private String BuildSortSql(SortCriteria criteria)
    {
        var property = _schema.GetProperty(criteria.Expression);
        var column = BuildColumnSql(property);
        var isNullable = _schema.IsNullable(property);

        if (criteria.Order == SortOrder.Descending)
            return isNullable ? $"{column} desc nulls last" : $"{column} desc";

        return isNullable ? $"{column} nulls first" : column;
    }

    private String BuildTableSql()
    {
        var table = QuoteIdentifier(_schema.TableName);
        var schema = _schema.SchemaName;

        return schema is null ? table : $"{QuoteIdentifier(schema)}.{table}";
    }

    private String BuildWhereSql(IEnumerable<FilterCriteria>? parameters)
    {
        var filter = String.Join(" and ", parameters?.Select(BuildFilterSql) ?? []);
        var where = $"{(String.IsNullOrWhiteSpace(filter) ? String.Empty : $"where {filter}")}";

        return where;
    }

    private static String CombineSql(params String[] fragments)
    {
        return String.Join(Environment.NewLine, fragments.Where(t => ! String.IsNullOrWhiteSpace(t)));
    }

    private static String FoldToLower(String identifier)
    {
        return String.Concat(identifier.Select(t => Char.IsAsciiLetterUpper(t) ? Char.ToLowerInvariant(t) : t));
    }

    private static RecordSchema<TRecord> GetSchema()
    {
        var schema = RecordSchema<TRecord>.Default;
        var property = schema.SelectableProperties.FirstOrDefault(t => Encoding.UTF8.GetByteCount(t.Name) > MaximumNameBytes);
        if (property is not null)
            throw new InvalidOperationException($"The name of {typeof(TRecord).Name}.{property.Name} is longer than the {MaximumNameBytes} bytes PostgreSQL keeps of a column name, so its value cannot be read back.");

        return schema;
    }

    private static String Quote(String identifier)
    {
        return $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private String QuoteIdentifier(String identifier)
    {
        var name = casing == IdentifierCasing.Fold ? FoldToLower(identifier) : identifier;

        return Quote(name);
    }
}
