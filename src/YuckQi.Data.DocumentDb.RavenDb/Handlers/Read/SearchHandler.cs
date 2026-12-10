using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;
using YuckQi.Data.DocumentDb.RavenDb.Internal;
using YuckQi.Data.DocumentDb.RavenDb.Internal.Extensions;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope>(QueryOptions? options = null) : SearchHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, options) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?;

public class SearchHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, QueryOptions? options = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?
{
    private readonly QueryOptions _options = options ?? new QueryOptions();

    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoCount(parameters, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var query = CreateQuery(parameters, scope);
        var total = await query.CountAsync(cancellationToken);

        return total;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoSearch(parameters, page, sort, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var query = CreatePageQuery(parameters, page, sort, scope);
        var documents = await query.ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(ToResults(documents, scope));

        return entities;
    }

    protected override IPage<TDomainEntity> DoSearchPage(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoSearchPage(parameters, page, sort, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<IPage<TDomainEntity>> DoSearchPage(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var query = CreatePageQuery(parameters, page, sort, scope).Statistics(out var statistics);
        var documents = await query.ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(ToResults(documents, scope));

        return new Page<TDomainEntity>(entities, ToTotalCount(statistics.TotalResults), page.PageNumber, page.PageSize);
    }

    private IAsyncDocumentQuery<TDocument> CreatePageQuery(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, IAsyncDocumentSession scope)
    {
        var query = CreateQuery(parameters, scope);
        var resolver = query.GetFieldResolver<TDocument>();
        var fields = sort.Select(t => (Field: resolver.Resolve(t.Expression), t.Order)).ToList();

        query = fields.Aggregate(query, (t, u) => u.Order == SortOrder.Ascending ? t.OrderBy(u.Field.Name, u.Field.Ordering) : t.OrderByDescending(u.Field.Name, u.Field.Ordering));

        if (! fields.Any(t => t.Field.IsIdentifier))
            query = query.OrderBy(DocumentField.IdentifierName);

        return query.Skip(page.GetOffset()).Take(page.PageSize);
    }

    private IAsyncDocumentQuery<TDocument> CreateQuery(IReadOnlyCollection<FilterCriteria> parameters, IAsyncDocumentSession scope)
    {
        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var query = scope.Advanced.AsyncDocumentQuery<TDocument>().ApplyFilter(parameters);
        if (! _options.WaitForNonStaleResults)
            return query;

        return query.WaitForNonStaleResults(_options.WaitForNonStaleResultsTimeout);
    }

    private IEnumerable<TDocument> ToResults(IEnumerable<TDocument> documents, IAsyncDocumentSession scope)
    {
        return typeof(TDomainEntity).IsAssignableFrom(typeof(TDocument)) ? scope.ToUntracked(documents) : documents;
    }

    private static Int32 ToTotalCount(Int64 total)
    {
        if (total > Int32.MaxValue)
            throw new InvalidOperationException($"The search matched {total} documents, more than the largest total count a page can report ({Int32.MaxValue}).");

        return (Int32) total;
    }
}
