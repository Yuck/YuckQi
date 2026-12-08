using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.MongoDb.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    private const String CaseInsensitiveOption = "i";

    private const String EscapedNullCharacter = @"\x00";

    private const String NullCharacter = "\0";

    public static FilterDefinition<TDocument>? ToFilterDefinition<TDocument>(this IEnumerable<FilterCriteria>? parameters)
    {
        if (parameters is null)
            return Builders<TDocument>.Filter.Empty;

        var builder = Builders<TDocument>.Filter;
        var result = new List<FilterDefinition<TDocument>>();

        foreach (var parameter in parameters)
            result.Add(ToFilterDefinition(builder, parameter));

        return builder.And(result);
    }

    private static IReadOnlyList<Object?> GetInValues(FilterCriteria parameter)
    {
        if (parameter.Value is String or Byte[])
            throw new ArgumentException($"{nameof(parameter.Value)} for {nameof(FilterOperation.In)} on '{parameter.FieldName}' must be a collection of values, not a single {parameter.Value.GetType().Name}.");

        if (parameter.Value is not IEnumerable values)
            throw new ArgumentException($"{nameof(parameter.Value)} must be convertible to {nameof(IEnumerable)}.");

        return values.Cast<Object?>().ToArray();
    }

    private static FilterDefinition<TDocument> ToContainsDefinition<TDocument>(FilterDefinitionBuilder<TDocument> builder, FilterCriteria parameter)
    {
        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? String.Empty;
        var pattern = Regex.Escape(text).Replace(NullCharacter, EscapedNullCharacter, StringComparison.Ordinal);
        var field = new StringFieldDefinition<TDocument>(parameter.FieldName);

        return builder.Regex(field, new BsonRegularExpression(pattern, CaseInsensitiveOption));
    }

    private static FilterDefinition<TDocument> ToFilterDefinition<TDocument>(FilterDefinitionBuilder<TDocument> builder, FilterCriteria parameter)
    {
        var field = new StringFieldDefinition<TDocument, Object?>(parameter.FieldName);

        return parameter.Operation switch
        {
            FilterOperation.Contains => ToContainsDefinition(builder, parameter),
            FilterOperation.Equal => builder.Eq(field, parameter.Value),
            FilterOperation.GreaterThan => builder.Gt(field, parameter.Value),
            FilterOperation.GreaterThanOrEqual => builder.Gte(field, parameter.Value),
            FilterOperation.In => builder.In(field, GetInValues(parameter)),
            FilterOperation.LessThan => builder.Lt(field, parameter.Value),
            FilterOperation.LessThanOrEqual => builder.Lte(field, parameter.Value),
            FilterOperation.NotEqual => builder.Not(builder.Eq(field, parameter.Value)),
            _ => throw new ArgumentOutOfRangeException("parameters", parameter.Operation, $"{nameof(FilterOperation)} '{parameter.Operation}' on '{parameter.FieldName}' is not supported.")
        };
    }
}
