using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Exceptions;
using YuckQi.Data.DocumentDb.MongoDb.Extensions;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.Handlers.Write;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(RevisionOptions? options = null, String? databaseName = null) : RevisionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null, databaseName) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope, TDocument>(RevisionOptions? options = null, IMapper? mapper = null, String? databaseName = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?
{
    private const String Operation = "revise";

    private static readonly Type DocumentType = typeof(TDocument);

    public override IEnumerable<TDomainEntity> Revise(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var documents = MapToDocuments(list);
        var filters = list.Zip(documents, GetIdentifierFilter).ToList();
        var result = collection.BulkWrite(scope, GetReplaceModels(filters, documents));
        if (! result.IsAcknowledged || result.MatchedCount == list.Count)
            return list;

        foreach (var (entity, filter) in list.Zip(filters))
            if (collection.CountDocuments(scope, filter, GetExistenceCountOptions()) == 0)
                throw new RevisionException<TDomainEntity, TIdentifier>(entity.Identifier);

        throw GetIncompleteRevisionException(result.MatchedCount, list.Count);
    }

    public override async Task<IEnumerable<TDomainEntity>> Revise(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var documents = MapToDocuments(list);
        var filters = list.Zip(documents, GetIdentifierFilter).ToList();
        var result = await collection.BulkWriteAsync(scope, GetReplaceModels(filters, documents), cancellationToken: cancellationToken);
        if (! result.IsAcknowledged || result.MatchedCount == list.Count)
            return list;

        foreach (var (entity, filter) in list.Zip(filters))
            if (await collection.CountDocumentsAsync(scope, filter, GetExistenceCountOptions(), cancellationToken) == 0)
                throw new RevisionException<TDomainEntity, TIdentifier>(entity.Identifier);

        throw GetIncompleteRevisionException(result.MatchedCount, list.Count);
    }

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var document = MapToData(entity) ?? throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);
        var filter = GetIdentifierFilter(entity, document);

        var result = collection.ReplaceOne(scope, filter, document);

        return ! result.IsAcknowledged || result.MatchedCount > 0;
    }

    protected override async Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var document = MapToData(entity) ?? throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);
        var filter = GetIdentifierFilter(entity, document);

        var result = await collection.ReplaceOneAsync(scope, filter, document, cancellationToken: cancellationToken);

        return ! result.IsAcknowledged || result.MatchedCount > 0;
    }

    private static CountOptions GetExistenceCountOptions()
    {
        return new CountOptions { Limit = 1 };
    }

    private static FilterDefinition<TDocument> GetIdentifierFilter(TDomainEntity entity, TDocument document)
    {
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();
        var identifier = document.GetIdentifier<TDocument, TIdentifier>();
        if (! EqualityComparer<TIdentifier>.Default.Equals(entity.Identifier, identifier))
            throw new DocumentMappingException<TDomainEntity, TDocument>(Operation, entity.Identifier, identifier);

        return Builders<TDocument>.Filter.Eq(field, identifier);
    }

    private static RevisionException<TDomainEntity, TIdentifier> GetIncompleteRevisionException(Int64 matchedCount, Int32 requestedCount)
    {
        var inner = new InvalidOperationException($"Revising {requestedCount} {typeof(TDocument).Name} documents matched only {matchedCount}, but every document exists now.");

        return new RevisionException<TDomainEntity, TIdentifier>(default, inner);
    }

    private static IEnumerable<WriteModel<TDocument>> GetReplaceModels(IEnumerable<FilterDefinition<TDocument>> filters, IEnumerable<TDocument> documents)
    {
        return filters.Zip(documents, (filter, document) => new ReplaceOneModel<TDocument>(filter, document));
    }

    private IReadOnlyList<TDocument> MapToDocuments(IReadOnlyCollection<TDomainEntity> entities)
    {
        var documents = MapToDataCollection(entities)?.ToList();
        if (documents is null || documents.Count != entities.Count || documents.Any(t => t is null))
            throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);

        return documents;
    }
}
