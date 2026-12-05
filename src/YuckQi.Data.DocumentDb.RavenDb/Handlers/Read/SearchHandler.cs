using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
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

        var query = sort.Aggregate(CreateQuery(parameters, scope), (t, u) => u.Order == SortOrder.Ascending ? t.OrderBy(u.Expression) : t.OrderByDescending(u.Expression));
        var documents = await query.Skip(page.GetOffset())
                                   .Take(page.PageSize)
                                   .ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(documents);

        return entities;
    }

    private IAsyncDocumentQuery<TDocument> CreateQuery(IReadOnlyCollection<FilterCriteria> parameters, IAsyncDocumentSession scope)
    {
        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var query = scope.Advanced.AsyncDocumentQuery<TDocument>().ApplyFilter(parameters);
        if (! _options.WaitForNonStaleResults)
            return query;

        return query.WaitForNonStaleResults(_options.WaitForNonStaleResultsTimeout);
    }
}
