using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Internal;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.MongoDb.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    private const String CaseInsensitiveOption = "i";

    private const String EscapedNullCharacter = @"\x00";

    private const String NullCharacter = "\0";

    public static FilterDefinition<TDocument>? ToFilterDefinition<TDocument>(this IEnumerable<FilterCriteria>? parameters)
    {
        var builder = Builders<TDocument>.Filter;
        var resolver = new DocumentFieldResolver<TDocument>();
        var result = parameters?.Select(t => ToFilterDefinition(builder, t, resolver.Resolve(t.FieldName))).ToList();
        if (result is null || result.Count == 0)
            return builder.Empty;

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

    private static FilterDefinition<TDocument> ToContainsDefinition<TDocument>(FilterDefinitionBuilder<TDocument> builder, FilterCriteria parameter, DocumentField member)
    {
        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? String.Empty;
        var pattern = Regex.Escape(text).Replace(NullCharacter, EscapedNullCharacter, StringComparison.Ordinal);
        var field = new StringFieldDefinition<TDocument>(member.Path);

        return builder.Regex(field, new BsonRegularExpression(pattern, CaseInsensitiveOption));
    }

    private static FilterDefinition<TDocument> ToFilterDefinition<TDocument>(FilterDefinitionBuilder<TDocument> builder, FilterCriteria parameter, DocumentField member)
    {
        var field = new StringFieldDefinition<TDocument, Object?>(member.ComparisonPath);
        var value = member.ToValue(parameter.Value);

        return parameter.Operation switch
        {
            FilterOperation.Contains => ToContainsDefinition(builder, parameter, member),
            FilterOperation.Equal => builder.Eq(field, value),
            FilterOperation.GreaterThan => builder.Gt(field, value),
            FilterOperation.GreaterThanOrEqual => builder.Gte(field, value),
            FilterOperation.In => builder.In(field, GetInValues(parameter).Select(member.ToValue)),
            FilterOperation.LessThan => builder.Lt(field, value),
            FilterOperation.LessThanOrEqual => builder.Lte(field, value),
            FilterOperation.NotEqual => builder.Not(builder.Eq(field, value)),
            _ => throw new ArgumentOutOfRangeException("parameters", parameter.Operation, $"{nameof(FilterOperation)} '{parameter.Operation}' on '{parameter.FieldName}' is not supported.")
        };
    }
}
