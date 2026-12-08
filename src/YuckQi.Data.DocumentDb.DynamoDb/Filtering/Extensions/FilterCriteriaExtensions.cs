using System.Collections;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DocumentModel;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.DynamoDb.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    public static QueryFilter ToQueryFilter(this IReadOnlyCollection<FilterCriteria> parameters)
    {
        return ToQueryFilter(parameters, DynamoDBEntryConversion.V1);
    }

    public static QueryFilter ToQueryFilter(this IReadOnlyCollection<FilterCriteria> parameters, DynamoDBEntryConversion conversion)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(conversion);

        EnsureOneConditionPerAttribute(parameters);

        var filter = new QueryFilter();

        foreach (var parameter in parameters)
        {
            if (parameter.Operation != FilterOperation.In && parameter.Value is null)
                filter.AddCondition(parameter.FieldName, ToNullOperator(parameter));
            else if (IsKeyConditionOperation(parameter.Operation))
                filter.AddCondition(parameter.FieldName, parameter.Operation.ToQueryOperator(), ToEntries(parameter, conversion));
            else
                filter.AddCondition(parameter.FieldName, parameter.Operation.ToScanOperator(), ToEntries(parameter, conversion));
        }

        return filter;
    }

    public static ScanFilter ToScanFilter(this IReadOnlyCollection<FilterCriteria> parameters)
    {
        return ToScanFilter(parameters, DynamoDBEntryConversion.V1);
    }

    public static ScanFilter ToScanFilter(this IReadOnlyCollection<FilterCriteria> parameters, DynamoDBEntryConversion conversion)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(conversion);

        EnsureOneConditionPerAttribute(parameters);

        var filter = new ScanFilter();

        foreach (var parameter in parameters)
        {
            if (parameter.Operation != FilterOperation.In && parameter.Value is null)
                filter.AddCondition(parameter.FieldName, ToNullOperator(parameter));
            else
                filter.AddCondition(parameter.FieldName, parameter.Operation.ToScanOperator(), ToEntries(parameter, conversion));
        }

        return filter;
    }

    private static void EnsureOneConditionPerAttribute(IReadOnlyCollection<FilterCriteria> parameters)
    {
        var duplicate = parameters.GroupBy(t => t.FieldName, StringComparer.Ordinal).FirstOrDefault(t => t.Count() > 1);
        if (duplicate is null)
            return;

        throw new ArgumentException($"The filters hold more than one condition on '{duplicate.Key}'; a {nameof(QueryFilter)} or {nameof(ScanFilter)} holds one condition per attribute.", nameof(parameters));
    }

    private static Boolean IsKeyConditionOperation(FilterOperation operation)
    {
        return operation is FilterOperation.Equal or FilterOperation.GreaterThan or FilterOperation.GreaterThanOrEqual or FilterOperation.LessThan or FilterOperation.LessThanOrEqual;
    }

    private static DynamoDBEntry[] ToEntries(FilterCriteria parameter, DynamoDBEntryConversion conversion)
    {
        if (parameter.Operation != FilterOperation.In)
            return [ToEntry(parameter.FieldName, parameter.Value, conversion)];

        if (parameter.Value is not IEnumerable values || parameter.Value is String or Byte[])
            throw new ArgumentException($"The filter on '{parameter.FieldName}' uses {nameof(FilterOperation.In)} and needs a collection of values.", nameof(parameter));

        var entries = values.Cast<Object?>().Select(t => ToEntry(parameter.FieldName, t, conversion)).ToArray();
        if (entries.Length == 0)
            throw new ArgumentException($"The filter on '{parameter.FieldName}' uses {nameof(FilterOperation.In)} with no values, which DynamoDB rejects.", nameof(parameter));

        return entries;
    }

    private static DynamoDBEntry ToEntry(String fieldName, Object? value, DynamoDBEntryConversion conversion)
    {
        if (value is null)
            return DynamoDBNull.Null;

        if (value is DynamoDBEntry entry)
            return entry;

        try
        {
            return conversion.ConvertToEntry(value.GetType(), value);
        }
        catch (InvalidOperationException exception)
        {
            throw new NotSupportedException($"The filter on '{fieldName}' uses a {value.GetType().Name} value, which cannot be converted to a DynamoDB attribute value.", exception);
        }
    }

    private static ScanOperator ToNullOperator(FilterCriteria parameter)
    {
        return parameter.Operation switch
        {
            FilterOperation.Equal => ScanOperator.IsNull,
            FilterOperation.NotEqual => ScanOperator.IsNotNull,
            _ => throw new ArgumentException($"The filter on '{parameter.FieldName}' compares to null with {parameter.Operation}; DynamoDB supports null only with {nameof(FilterOperation.Equal)} and {nameof(FilterOperation.NotEqual)}.", nameof(parameter))
        };
    }
}
