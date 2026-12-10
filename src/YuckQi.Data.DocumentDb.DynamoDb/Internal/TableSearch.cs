using System.Collections;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read.Options;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.DynamoDb.Internal;

internal sealed class TableSearch
{
    private const String FilterPrefix = "f";
    private const Int32 InOperandLimit = 100;
    private const String KeyPrefix = "k";

    private readonly Boolean _consistentRead;
    private readonly IReadOnlyList<(FilterCriteria Criterion, AttributePath Path)> _filters;
    private readonly ITable _table;
    private readonly FilterValueConverter _values;

    public TableSearch(IDynamoDBContext context, ITable table, Type documentType, IReadOnlyCollection<FilterCriteria>? parameters, DynamoDBEntryConversion conversion, ReadOptions options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(documentType);
        ArgumentNullException.ThrowIfNull(conversion);
        ArgumentNullException.ThrowIfNull(options);

        var converters = (context as DynamoDBContext)?.ConverterCache ?? [];

        _consistentRead = options.ConsistentRead;
        _table = table;
        _values = new FilterValueConverter(conversion, converters);

        var resolver = new AttributePathResolver(documentType, GetKeyNames(), converters, options.AllowUnmappedFields);

        _filters = (parameters ?? []).Select(t => (ToMaterialized(t), resolver.Resolve(t.FieldName))).ToList();
    }

    public async Task<Int32> Count(CancellationToken cancellationToken)
    {
        if (IsUnsatisfiable())
            return 0;

        var search = CreateSearch(true);
        var count = 0;

        while (! search.IsDone)
        {
            var documents = await search.GetNextSetAsync(cancellationToken);

            count += documents.Count;
        }

        return count;
    }

    public Task<IReadOnlyList<Document>> GetDocuments(CancellationToken cancellationToken)
    {
        return GetDocuments(Int32.MaxValue, cancellationToken);
    }

    public async Task<IReadOnlyList<Document>> GetDocuments(Int32 maximum, CancellationToken cancellationToken)
    {
        if (IsUnsatisfiable())
            return [];

        var search = CreateSearch(false);
        var documents = new List<Document>();

        while (! search.IsDone && documents.Count < maximum)
            documents.AddRange(await search.GetNextSetAsync(cancellationToken));

        return documents;
    }

    private static String AddValue(Expression expression, String placeholder, DynamoDBEntry value)
    {
        var name = $":{placeholder}";

        expression.ExpressionAttributeValues[name] = value;

        return name;
    }

    private Boolean CanQuery()
    {
        var hashKeys = _table.HashKeys ?? [];
        if (hashKeys.Count == 0)
            return false;

        foreach (var hashKey in hashKeys)
        {
            var criteria = GetCriteria(hashKey);
            if (criteria.Count != 1 || criteria[0].Operation != FilterOperation.Equal || criteria[0].Value is null)
                return false;
        }

        foreach (var rangeKey in _table.RangeKeys ?? [])
        {
            var criteria = GetCriteria(rangeKey);
            if (criteria.Count > 1)
                return false;

            if (criteria.Count == 1 && (! IsKeyConditionOperation(criteria[0].Operation) || criteria[0].Value is null))
                return false;
        }

        return true;
    }

    private ISearch CreateSearch(Boolean keysOnly)
    {
        var keys = GetKeyNames();
        var projected = keysOnly && keys.Count > 0;
        var select = projected ? SelectValues.SpecificAttributes : SelectValues.AllAttributes;

        if (! CanQuery())
        {
            var scan = new ScanOperationConfig
            {
                AttributesToGet = projected ? [.. keys] : null,
                CollectResults = false,
                ConsistentRead = _consistentRead,
                FilterExpression = ToExpression(_filters, FilterPrefix),
                Select = select
            };

            return _table.Scan(scan);
        }

        var query = new QueryOperationConfig
        {
            AttributesToGet = projected ? [.. keys] : null,
            CollectResults = false,
            ConsistentRead = _consistentRead,
            FilterExpression = ToExpression(_filters.Where(t => ! IsKey(t.Path, keys)), FilterPrefix),
            KeyExpression = ToExpression(_filters.Where(t => IsKey(t.Path, keys)), KeyPrefix),
            Select = select
        };

        return _table.Query(query);
    }

    private List<FilterCriteria> GetCriteria(String attributeName)
    {
        return _filters.Where(t => t.Path.Names.Count == 1 && String.Equals(t.Path.Names[0], attributeName, StringComparison.Ordinal)).Select(t => t.Criterion).ToList();
    }

    private HashSet<String> GetKeyNames()
    {
        var hashKeys = _table.HashKeys ?? [];
        var rangeKeys = _table.RangeKeys ?? [];

        return new HashSet<String>(hashKeys.Concat(rangeKeys), StringComparer.Ordinal);
    }

    private static Boolean IsKey(AttributePath path, HashSet<String> keys)
    {
        return path.Names.Count == 1 && keys.Contains(path.Names[0]);
    }

    private static Boolean IsKeyConditionOperation(FilterOperation operation)
    {
        return operation is FilterOperation.Equal or FilterOperation.GreaterThan or FilterOperation.GreaterThanOrEqual or FilterOperation.LessThan or FilterOperation.LessThanOrEqual;
    }

    private Boolean IsUnsatisfiable()
    {
        return _filters.Any(t => t.Criterion.Operation == FilterOperation.In && t.Criterion.Value is IReadOnlyCollection<Object?> { Count: 0 });
    }

    private String ToComparison(FilterCriteria criterion, AttributePath attributePath, String path, String placeholder, Expression expression)
    {
        var value = AddValue(expression, placeholder, _values.ToEntry(criterion.FieldName, attributePath, criterion.Value));

        return criterion.Operation switch
        {
            FilterOperation.Contains => $"contains({path}, {value})",
            FilterOperation.Equal => $"{path} = {value}",
            FilterOperation.GreaterThan => $"{path} > {value}",
            FilterOperation.GreaterThanOrEqual => $"{path} >= {value}",
            FilterOperation.LessThan => $"{path} < {value}",
            FilterOperation.LessThanOrEqual => $"{path} <= {value}",
            FilterOperation.NotEqual => $"{path} <> {value}",
            _ => throw new ArgumentOutOfRangeException(nameof(criterion), criterion.Operation, null)
        };
    }

    private String ToCondition(FilterCriteria criterion, AttributePath attributePath, String placeholder, Expression expression)
    {
        var path = ToPath(attributePath.Names, placeholder, expression);

        if (criterion.Operation == FilterOperation.In)
            return ToInCondition(criterion, attributePath, path, placeholder, expression);

        if (criterion.Value is null)
            return ToNullCondition(criterion, path, placeholder, expression);

        return ToComparison(criterion, attributePath, path, placeholder, expression);
    }

    private Expression? ToExpression(IEnumerable<(FilterCriteria Criterion, AttributePath Path)> filters, String prefix)
    {
        var expression = new Expression();
        var conditions = new List<String>();

        foreach (var (criterion, path) in filters)
            conditions.Add(ToCondition(criterion, path, $"{prefix}{conditions.Count}", expression));

        if (conditions.Count == 0)
            return null;

        expression.ExpressionStatement = String.Join(" AND ", conditions);

        return expression;
    }

    private String ToInCondition(FilterCriteria criterion, AttributePath attributePath, String path, String placeholder, Expression expression)
    {
        if (criterion.Value is not IReadOnlyCollection<Object?> values)
            throw new ArgumentException($"The filter on '{criterion.FieldName}' uses {nameof(FilterOperation.In)} and needs a collection of values.", nameof(criterion));

        var names = new List<String>();

        foreach (var value in values)
            names.Add(AddValue(expression, $"{placeholder}_{names.Count}", _values.ToEntry(criterion.FieldName, attributePath, value)));

        var groups = names.Chunk(InOperandLimit).Select(t => $"{path} IN ({String.Join(", ", t)})").ToList();
        if (groups.Count == 1)
            return groups[0];

        return $"({String.Join(" OR ", groups)})";
    }

    private static FilterCriteria ToMaterialized(FilterCriteria criterion)
    {
        if (criterion.Operation != FilterOperation.In || criterion.Value is not IEnumerable values || criterion.Value is String or Byte[])
            return criterion;

        return criterion with { Value = values.Cast<Object?>().ToList() };
    }

    private static String ToNullCondition(FilterCriteria criterion, String path, String placeholder, Expression expression)
    {
        return criterion.Operation switch
        {
            FilterOperation.Equal => $"(attribute_not_exists({path}) OR attribute_type({path}, {AddValue(expression, placeholder, "NULL")}))",
            FilterOperation.NotEqual => $"(attribute_exists({path}) AND NOT attribute_type({path}, {AddValue(expression, placeholder, "NULL")}))",
            _ => throw new ArgumentException($"The filter on '{criterion.FieldName}' compares to null with {criterion.Operation}; DynamoDB supports null only with {nameof(FilterOperation.Equal)} and {nameof(FilterOperation.NotEqual)}.", nameof(criterion))
        };
    }

    private static String ToPath(IReadOnlyList<String> attributePath, String placeholder, Expression expression)
    {
        var names = new List<String>();

        foreach (var segment in attributePath)
        {
            var name = $"#{placeholder}_{names.Count}";

            expression.ExpressionAttributeNames[name] = segment;
            names.Add(name);
        }

        return String.Join(".", names);
    }
}
