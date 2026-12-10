using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;
using YuckQi.Data.DocumentDb.RavenDb.Internal.Extensions;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope>(QueryOptions? options = null) : RetrievalHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, options) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, QueryOptions? options = null) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?
{
    private readonly QueryOptions _options = options ?? new QueryOptions();

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoGet(identifier, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var id = identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions);
        var document = await scope.LoadAsync<TDocument>(id, cancellationToken);
        var entity = MapToEntity(ToResult(document, scope));

        return entity;
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoGet(parameters, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var query = CreateQuery(parameters, scope);
        var document = await query.SingleOrDefaultAsync(cancellationToken);
        var entity = MapToEntity(ToResult(document, scope));

        return entity;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoGetList(parameters, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var query = CreateQuery(parameters, scope);
        var documents = await query.ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(ToResults(documents, scope));

        return entities;
    }

    private IAsyncDocumentQuery<TDocument> CreateQuery(IReadOnlyCollection<FilterCriteria>? parameters, IAsyncDocumentSession scope)
    {
        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var query = scope.Advanced.AsyncDocumentQuery<TDocument>().ApplyFilter(parameters);
        if (! _options.WaitForNonStaleResults)
            return query;

        return query.WaitForNonStaleResults(_options.WaitForNonStaleResultsTimeout);
    }

    private TDocument? ToResult(TDocument? document, IAsyncDocumentSession scope)
    {
        return document is TDomainEntity ? scope.ToUntracked(document) : document;
    }

    private IEnumerable<TDocument> ToResults(IEnumerable<TDocument> documents, IAsyncDocumentSession scope)
    {
        return typeof(TDomainEntity).IsAssignableFrom(typeof(TDocument)) ? scope.ToUntracked(documents) : documents;
    }
}
