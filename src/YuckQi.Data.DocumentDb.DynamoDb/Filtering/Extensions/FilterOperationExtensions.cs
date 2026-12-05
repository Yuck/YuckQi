using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DocumentModel;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.DynamoDb.Filtering.Extensions;

public static class FilterOperationExtensions
{
    public static ComparisonOperator ToComparisonOperator(this FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.Contains => ComparisonOperator.CONTAINS,
            FilterOperation.Equal => ComparisonOperator.EQ,
            FilterOperation.GreaterThan => ComparisonOperator.GT,
            FilterOperation.GreaterThanOrEqual => ComparisonOperator.GE,
            FilterOperation.In => ComparisonOperator.IN,
            FilterOperation.LessThan => ComparisonOperator.LT,
            FilterOperation.LessThanOrEqual => ComparisonOperator.LE,
            FilterOperation.NotEqual => ComparisonOperator.NE,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }

    public static QueryOperator ToQueryOperator(this FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.Equal => QueryOperator.Equal,
            FilterOperation.GreaterThan => QueryOperator.GreaterThan,
            FilterOperation.GreaterThanOrEqual => QueryOperator.GreaterThanOrEqual,
            FilterOperation.LessThan => QueryOperator.LessThan,
            FilterOperation.LessThanOrEqual => QueryOperator.LessThanOrEqual,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }

    public static ScanOperator ToScanOperator(this FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.Contains => ScanOperator.Contains,
            FilterOperation.Equal => ScanOperator.Equal,
            FilterOperation.GreaterThan => ScanOperator.GreaterThan,
            FilterOperation.GreaterThanOrEqual => ScanOperator.GreaterThanOrEqual,
            FilterOperation.In => ScanOperator.In,
            FilterOperation.LessThan => ScanOperator.LessThan,
            FilterOperation.LessThanOrEqual => ScanOperator.LessThanOrEqual,
            FilterOperation.NotEqual => ScanOperator.NotEqual,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }
}
