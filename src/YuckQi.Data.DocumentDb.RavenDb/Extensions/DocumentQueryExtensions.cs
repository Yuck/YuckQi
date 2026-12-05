using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Raven.Client.Documents.Session;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.RavenDb.Extensions;

public static class DocumentQueryExtensions
{
    private const String CaseInsensitiveOption = "(?i)";

    public static IAsyncDocumentQuery<TDocument> ApplyFilter<TDocument>(this IAsyncDocumentQuery<TDocument> query, IEnumerable<FilterCriteria>? parameters)
    {
        return ApplyCriteria<TDocument, IAsyncDocumentQuery<TDocument>>(query, parameters);
    }

    public static IDocumentQuery<TDocument> ApplyFilter<TDocument>(this IDocumentQuery<TDocument> query, IEnumerable<FilterCriteria>? parameters)
    {
        return ApplyCriteria<TDocument, IDocumentQuery<TDocument>>(query, parameters);
    }

    private static TQuery ApplyCriteria<TDocument, TQuery>(TQuery query, IEnumerable<FilterCriteria>? parameters) where TQuery : IDocumentQueryBase<TDocument, TQuery>
    {
        if (parameters is null)
            return query;

        foreach (var parameter in parameters)
        {
            query = parameter.Operation switch
            {
                FilterOperation.Contains => WhereContains<TDocument, TQuery>(query, parameter),
                FilterOperation.Equal => query.WhereEquals(parameter.FieldName, parameter.Value),
                FilterOperation.GreaterThan => query.WhereGreaterThan(parameter.FieldName, parameter.Value),
                FilterOperation.GreaterThanOrEqual => query.WhereGreaterThanOrEqual(parameter.FieldName, parameter.Value),
                FilterOperation.In => query.WhereIn(parameter.FieldName, GetInValues(parameter)),
                FilterOperation.LessThan => query.WhereLessThan(parameter.FieldName, parameter.Value),
                FilterOperation.LessThanOrEqual => query.WhereLessThanOrEqual(parameter.FieldName, parameter.Value),
                FilterOperation.NotEqual => query.WhereNotEquals(parameter.FieldName, parameter.Value),
                _ => throw new ArgumentOutOfRangeException(nameof(parameters), parameter.Operation, $"{nameof(FilterOperation)} '{parameter.Operation}' on '{parameter.FieldName}' is not supported.")
            };
        }

        return query;
    }

    private static IReadOnlyList<Object> GetInValues(FilterCriteria parameter)
    {
        if (parameter.Value is String or Byte[])
            throw new ArgumentException($"{nameof(parameter.Value)} for {nameof(FilterOperation.In)} on '{parameter.FieldName}' must be a collection of values, not a single {parameter.Value.GetType().Name}.");

        if (parameter.Value is not IEnumerable values)
            throw new ArgumentException($"{nameof(parameter.Value)} must be convertible to {nameof(IEnumerable)}.");

        return values.Cast<Object>().ToArray();
    }

    private static TQuery WhereContains<TDocument, TQuery>(TQuery query, FilterCriteria parameter) where TQuery : IDocumentQueryBase<TDocument, TQuery>
    {
        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? String.Empty;
        var pattern = CaseInsensitiveOption + Regex.Escape(text.ToLowerInvariant());
        var result = query.WhereRegex(parameter.FieldName, pattern).WhereNotEquals(parameter.FieldName, default(Object));
        if (text.Length == 0)
            return result;

        return result.WhereNotEquals(parameter.FieldName, String.Empty);
    }
}
