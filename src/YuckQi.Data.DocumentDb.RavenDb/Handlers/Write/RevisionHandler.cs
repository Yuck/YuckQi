using Raven.Client;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(RevisionOptions? options = null) : RevisionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope, TDocument>(RevisionOptions? options = null, IMapper? mapper = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?
{
    public override IEnumerable<TDomainEntity> Revise(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => Revise(entities, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    public override async Task<IEnumerable<TDomainEntity>> Revise(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var documents = MapToDocuments(list);
        var ids = list.Select(t => t.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions)).ToList();
        var distinct = new HashSet<String>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < list.Count; i++)
            if (! distinct.Add(ids[i]))
                throw new RevisionException<TDomainEntity, TIdentifier>(list[i].Identifier, new InvalidOperationException($"Document id '{ids[i]}' occurs more than once in the batch."));

        var loaded = await scope.LoadAsync<TDocument>(distinct, cancellationToken);
        var stored = new Dictionary<String, TDocument>(loaded, StringComparer.OrdinalIgnoreCase);
        var targets = new List<TDocument>();

        for (var i = 0; i < list.Count; i++)
        {
            if (! stored.TryGetValue(ids[i], out var target) || target is null)
                throw new RevisionException<TDomainEntity, TIdentifier>(list[i].Identifier);

            targets.Add(target);
        }

        for (var i = 0; i < list.Count; i++)
            ThrowIfTracked(list[i], documents[i], targets[i], scope);

        for (var i = 0; i < list.Count; i++)
            await Replace(list[i], documents[i], targets[i], scope, cancellationToken);

        return list;
    }

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoRevise(entity, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var document = MapToData(entity) ?? throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entity to {typeof(TDocument).Name} document.");
        var target = await scope.LoadAsync<TDocument>(entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions), cancellationToken);
        if (target is null)
            return false;

        await Replace(entity, document, target, scope, cancellationToken);

        return true;
    }

    private IReadOnlyList<TDocument> MapToDocuments(IReadOnlyCollection<TDomainEntity> entities)
    {
        var documents = MapToDataCollection(entities)?.ToList();
        if (documents is null || documents.Count != entities.Count || documents.Any(t => t is null))
            throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entities to {typeof(TDocument).Name} documents.");

        return documents;
    }

    private static async Task Replace(TDomainEntity entity, TDocument document, TDocument target, IAsyncDocumentSession scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(target);

        if (ReferenceEquals(document, target))
            return;

        ThrowIfTracked(entity, document, target, scope);

        var id = entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions);
        var metadata = scope.Advanced.GetMetadataFor(target).ToList();
        var changeVector = scope.Advanced.GetChangeVectorFor(target) ?? String.Empty;

        document.SetDocumentId(entity.Identifier, scope.Advanced.DocumentStore.Conventions);

        scope.Advanced.Evict(target);

        await scope.StoreAsync(document, changeVector, id, cancellationToken);

        var replaced = scope.Advanced.GetMetadataFor(document);

        foreach (var (key, value) in metadata)
            if (key == Constants.Documents.Metadata.Collection || ! replaced.ContainsKey(key))
                replaced[key] = value;
    }

    private static void ThrowIfTracked(TDomainEntity entity, TDocument document, TDocument target, IAsyncDocumentSession scope)
    {
        if (document is null || ReferenceEquals(document, target))
            return;

        var tracked = scope.Advanced.GetDocumentId(document);
        if (tracked is not null)
            throw new RevisionException<TDomainEntity, TIdentifier>(entity.Identifier, new InvalidOperationException($"The {typeof(TDocument).Name} document to store is already tracked by the session as '{tracked}'."));
    }
}
