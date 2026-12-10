using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(CreationOptions<TIdentifier>? options = null) : CreationHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?;

public class CreationHandler<TDomainEntity, TIdentifier, TScope, TDocument>(CreationOptions<TIdentifier>? options = null, IMapper? mapper = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?
{
    public override IEnumerable<TDomainEntity> Create(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => Create(entities, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    public override async Task<IEnumerable<TDomainEntity>> Create(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var list = entities.Select(PreProcess).ToList();
        var documents = MapToDocuments(list);
        var ids = new HashSet<String>(StringComparer.OrdinalIgnoreCase);

        foreach (var document in documents)
            ThrowIfTracked(document, scope);

        foreach (var entity in list)
        {
            if (! IsIdentifierSet(entity.Identifier))
                continue;

            var id = entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions);
            if (! ids.Add(id))
                throw new CreationException<TDomainEntity>(new InvalidOperationException($"Document id '{id}' occurs more than once in the batch."));

            await ThrowIfExists(id, scope, cancellationToken);
        }

        var identifiers = new List<TIdentifier>();

        try
        {
            for (var i = 0; i < list.Count; i++)
                identifiers.Add(await Store(list[i], documents[i], scope, cancellationToken));
        }
        catch
        {
            foreach (var document in documents.Take(identifiers.Count + 1))
                Evict(document, scope);

            throw;
        }

        for (var i = 0; i < list.Count; i++)
            list[i].Identifier = identifiers[i];

        return list;
    }

    protected override TIdentifier? DoCreate(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoCreate(entity, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var document = MapToData(entity) ?? throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entity to {typeof(TDocument).Name} document.");

        ThrowIfTracked(document, scope);

        if (IsIdentifierSet(entity.Identifier))
            await ThrowIfExists(entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions), scope, cancellationToken);

        try
        {
            return await Store(entity, document, scope, cancellationToken);
        }
        catch
        {
            Evict(document, scope);

            throw;
        }
    }

    private static void Evict(TDocument document, IAsyncDocumentSession scope)
    {
        if (document is not null)
            scope.Advanced.Evict(document);
    }

    private IReadOnlyList<TDocument> MapToDocuments(IReadOnlyCollection<TDomainEntity> entities)
    {
        var documents = MapToDataCollection(entities)?.ToList();
        if (documents is null || documents.Count != entities.Count || documents.Any(t => t is null))
            throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entities to {typeof(TDocument).Name} documents.");

        return documents;
    }

    private static TIdentifier? ReadIdentifier(TDocument document, IAsyncDocumentSession scope)
    {
        try
        {
            return document.GetIdentifier<TDocument, TIdentifier>(scope.Advanced.DocumentStore.Conventions);
        }
        catch (InvalidOperationException exception)
        {
            throw new CreationException<TDomainEntity>(exception);
        }
    }

    private async Task<TIdentifier> Store(TDomainEntity entity, TDocument document, IAsyncDocumentSession scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (IsIdentifierSet(entity.Identifier))
        {
            document.SetDocumentId(entity.Identifier, scope.Advanced.DocumentStore.Conventions);

            await StoreOrThrow(() => scope.StoreAsync(document, String.Empty, entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions), cancellationToken));

            return entity.Identifier;
        }

        await StoreOrThrow(() => scope.StoreAsync(document, cancellationToken));

        var identifier = ReadIdentifier(document, scope);
        if (IsIdentifierSet(identifier))
            return identifier;

        throw new CreationException<TDomainEntity>();
    }

    private static async Task StoreOrThrow(Func<Task> store)
    {
        try
        {
            await store();
        }
        catch (InvalidOperationException exception)
        {
            throw new CreationException<TDomainEntity>(exception);
        }
    }

    private static async Task ThrowIfExists(String id, IAsyncDocumentSession scope, CancellationToken cancellationToken)
    {
        if (await scope.Advanced.ExistsAsync(id, cancellationToken))
            throw new CreationException<TDomainEntity>(new InvalidOperationException($"A document with id '{id}' already exists."));
    }

    private static void ThrowIfTracked(TDocument document, IAsyncDocumentSession scope)
    {
        if (document is null)
            return;

        var id = scope.Advanced.GetDocumentId(document);
        if (id is not null)
            throw new CreationException<TDomainEntity>(new InvalidOperationException($"The {typeof(TDocument).Name} document is already tracked by the session as '{id}'."));
    }
}
