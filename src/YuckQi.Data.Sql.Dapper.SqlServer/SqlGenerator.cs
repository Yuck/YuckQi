using System.Data;
using System.Reflection;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;

namespace YuckQi.Data.Sql.Dapper.SqlServer;

public class SqlGenerator<TRecord> : ISqlGenerator<TRecord>
{
    private const String SelectAffectedRows = "select @@rowcount;";

    private static readonly DbTypeMap DefaultDbTypeMap = new(new Dictionary<Type, DbType>
    {
        { typeof(Boolean), DbType.Boolean },
        { typeof(Byte), DbType.Byte },
        { typeof(Byte[]), DbType.Binary },
        { typeof(DateOnly), DbType.Date },
        { typeof(DateTime), DbType.DateTime2 },
        { typeof(DateTimeOffset), DbType.DateTimeOffset },
        { typeof(Decimal), DbType.Decimal },
        { typeof(Double), DbType.Double },
        { typeof(Guid), DbType.Guid },
        { typeof(Int16), DbType.Int16 },
        { typeof(Int32), DbType.Int32 },
        { typeof(Int64), DbType.Int64 },
        { typeof(SByte), DbType.Int16 },
        { typeof(Single), DbType.Single },
        { typeof(String), DbType.String },
        { typeof(TimeOnly), DbType.Time },
        { typeof(UInt16), DbType.Int32 },
        { typeof(UInt32), DbType.Int64 },
        { typeof(UInt64), DbType.Decimal }
    });

    private static readonly FilterParameterNames ParameterNames = new();
    private readonly RecordSchema<TRecord> _schema = RecordSchema<TRecord>.Default;

    public AffectedRowsRetrieval AffectedRowsRetrieval => AffectedRowsRetrieval.Scalar;

    public DbTypeMap DbTypeMap => DefaultDbTypeMap;

    public GeneratedKeyRetrieval GeneratedKeyRetrieval => GeneratedKeyRetrieval.Scalar;

    public Int32? ParameterLimit => 2098;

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
        var sql = CombineSql($"{CombineSql(delete, where)};", SelectAffectedRows);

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
        if (key is null)
            return CombineSql(insert, $"{values};", SelectAffectedRows);

        var column = BuildColumnSql(key);
        var variable = BuildParameterSql(BuildGeneratedKeyVariableName(properties));

        var declare = $"declare {variable} table ({column} sql_variant);";
        var output = $"output inserted.{column} into {variable}";
        var select = $"select {column} from {variable};";
        var sql = CombineSql(declare, insert, output, $"{values};", select);

        return sql;
    }

    public String GenerateSearchQuery(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort)
    {
        var columns = BuildColumnsSql();

        var select = $"select {columns}";
        var from = BuildFromSql();
        var where = BuildWhereSql(parameters);
        var order = BuildOrderSql(sort);
        var limit = $"offset {page.GetOffset()} rows fetch first {page.PageSize} rows only";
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
        var sql = CombineSql($"{CombineSql(update, set, where)};", SelectAffectedRows);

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
                       : $"{QuoteIdentifier(column)} {QuoteIdentifier(t.Name)}";
        }));

        return columns;
    }

    private static String BuildComparison(Object? value, FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.Contains => "like",
            FilterOperation.Equal => value is not null ? "=" : "is",
            FilterOperation.GreaterThan => ">",
            FilterOperation.GreaterThanOrEqual => ">=",
            FilterOperation.LessThan => "<",
            FilterOperation.LessThanOrEqual => "<=",
            FilterOperation.NotEqual => value is not null ? "!=" : "is not",
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }

    private String BuildFilterSql(FilterCriteria criteria, Int32 index, Boolean exceedsLimit)
    {
        var column = BuildColumnSql(criteria.FieldName);

        if (criteria is { Operation: FilterOperation.Contains, Value: null })
            throw new ArgumentException($"{nameof(criteria.Value)} is required for {nameof(FilterOperation.Contains)}.");

        if (exceedsLimit && criteria.HasJsonInValues())
            return BuildInJsonSql(column, criteria.GetInValues(), index);

        if (criteria.Operation == FilterOperation.In)
            return BuildInSql(column, criteria.GetInValues(), index);

        var comparison = BuildComparison(criteria.Value, criteria.Operation);
        var parameter = criteria.Value is not null ? BuildParameterSql(ParameterNames.ForCriterion(index)) : "null";

        if (criteria.Operation == FilterOperation.Contains)
            return $"(lower(cast({column} as nvarchar(max))) {comparison} lower(replace({parameter}, '[', '\\[')) escape '\\')";

        if (criteria is { Operation: FilterOperation.NotEqual, Value: not null } && ! _schema.IsRequired(_schema.GetProperty(criteria.FieldName)))
            return $"({column} {comparison} {parameter} or {column} is null)";

        return $"({column} {comparison} {parameter})";
    }

    private String BuildFromSql()
    {
        return $"from {BuildTableSql()}";
    }

    private String BuildGeneratedKeyVariableName(IEnumerable<PropertyInfo> properties)
    {
        var names = properties.Select(t => _schema.GetParameterName(t, ParameterNaming)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var name = "inserted";

        while (names.Contains(name))
            name = $"_{name}";

        return name;
    }

    private static String BuildInJsonSql(String column, IReadOnlyList<Object?> values, Int32 index)
    {
        var type = values.First(t => t is not null) switch
        {
            Guid => "uniqueidentifier",
            String => "nvarchar(max)",
            _ => "bigint"
        };
        var set = $"select [value] from openjson({BuildParameterSql(ParameterNames.ForCriterion(index))}) with ([value] {type} '$')";

        if (values.Contains(null))
            return $"({column} in ({set}) or {column} is null)";

        return $"({column} in ({set}))";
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
            return "order by (select null)";

        return $"order by {columns}";
    }

    private static String BuildParameterSql(String name)
    {
        return $"@{name}";
    }

    private String BuildSortSql(SortCriteria criteria)
    {
        var column = BuildColumnSql(criteria.Expression);

        return criteria.Order == SortOrder.Descending ? $"{column} desc" : column;
    }

    private String BuildTableSql()
    {
        var table = QuoteIdentifier(_schema.TableName);
        var schema = _schema.SchemaName;

        return schema is null ? table : $"{QuoteIdentifier(schema)}.{table}";
    }

    private String BuildWhereSql(IReadOnlyCollection<FilterCriteria>? parameters)
    {
        var exceedsLimit = parameters.ExceedsParameterLimit(ParameterLimit);
        var filter = String.Join(" and ", parameters?.Select((t, i) => BuildFilterSql(t, i, exceedsLimit)) ?? []);
        var where = $"{(String.IsNullOrWhiteSpace(filter) ? String.Empty : $"where {filter}")}";

        return where;
    }

    private static String CombineSql(params String[] fragments)
    {
        return String.Join(Environment.NewLine, fragments.Where(t => ! String.IsNullOrWhiteSpace(t)));
    }

    private static String QuoteIdentifier(String identifier)
    {
        return $"[{identifier.Replace("]", "]]", StringComparison.Ordinal)}]";
    }
}
