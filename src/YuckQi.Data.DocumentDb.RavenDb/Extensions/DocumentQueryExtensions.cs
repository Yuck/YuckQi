using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Internal;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.RavenDb.Extensions;

public static class DocumentQueryExtensions
{
    private const String CaseInsensitiveOption = "(?i)";

    private static readonly DocumentConventions DefaultConventions = new ();

    public static IAsyncDocumentQuery<TDocument> ApplyFilter<TDocument>(this IAsyncDocumentQuery<TDocument> query, IEnumerable<FilterCriteria>? parameters)
    {
        return ApplyCriteria<TDocument, IAsyncDocumentQuery<TDocument>>(query, parameters);
    }

    public static IDocumentQuery<TDocument> ApplyFilter<TDocument>(this IDocumentQuery<TDocument> query, IEnumerable<FilterCriteria>? parameters)
    {
        return ApplyCriteria<TDocument, IDocumentQuery<TDocument>>(query, parameters);
    }

    internal static DocumentFieldResolver<TDocument> GetFieldResolver<TDocument>(this Object query)
    {
        var conventions = (query as IAbstractDocumentQuery<TDocument>)?.Conventions ?? DefaultConventions;

        return new DocumentFieldResolver<TDocument>(conventions);
    }

    private static TQuery ApplyCriteria<TDocument, TQuery>(TQuery query, IEnumerable<FilterCriteria>? parameters) where TQuery : IDocumentQueryBase<TDocument, TQuery>
    {
        if (parameters is null)
            return query;

        var resolver = query.GetFieldResolver<TDocument>();

        foreach (var parameter in parameters)
        {
            var field = resolver.Resolve(parameter.FieldName);
            var name = field.Name;
            var value = parameter.Operation is FilterOperation.Contains or FilterOperation.In ? null : field.ToValue(parameter.Value);

            query = parameter.Operation switch
            {
                FilterOperation.Contains => WhereContains<TDocument, TQuery>(query, parameter, name),
                FilterOperation.Equal => query.WhereEquals(name, value),
                FilterOperation.GreaterThan => query.WhereGreaterThan(name, value),
                FilterOperation.GreaterThanOrEqual => query.WhereGreaterThanOrEqual(name, value),
                FilterOperation.In => query.WhereIn(name, GetInValues(parameter, field)),
                FilterOperation.LessThan => query.WhereLessThan(name, value),
                FilterOperation.LessThanOrEqual => query.WhereLessThanOrEqual(name, value),
                FilterOperation.NotEqual => query.WhereNotEquals(name, value),
                _ => throw new ArgumentOutOfRangeException(nameof(parameters), parameter.Operation, $"{nameof(FilterOperation)} '{parameter.Operation}' on '{parameter.FieldName}' is not supported.")
            };
        }

        return query;
    }

    private static IReadOnlyList<Object> GetInValues(FilterCriteria parameter, DocumentField field)
    {
        if (parameter.Value is String or Byte[])
            throw new ArgumentException($"{nameof(parameter.Value)} for {nameof(FilterOperation.In)} on '{parameter.FieldName}' must be a collection of values, not a single {parameter.Value.GetType().Name}.");

        if (parameter.Value is not IEnumerable values)
            throw new ArgumentException($"{nameof(parameter.Value)} must be convertible to {nameof(IEnumerable)}.");

        return values.Cast<Object>().Select(t => field.ToValue(t) ?? t).ToArray();
    }

    private static TQuery WhereContains<TDocument, TQuery>(TQuery query, FilterCriteria parameter, String name) where TQuery : IDocumentQueryBase<TDocument, TQuery>
    {
        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? String.Empty;
        var pattern = CaseInsensitiveOption + Regex.Escape(text.ToLowerInvariant());
        var result = query.WhereRegex(name, pattern).WhereNotEquals(name, default(Object));
        if (text.Length == 0)
            return result;

        return result.WhereNotEquals(name, String.Empty);
    }
}
