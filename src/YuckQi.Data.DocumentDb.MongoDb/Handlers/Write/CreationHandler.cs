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

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(CreationOptions<TIdentifier>? options = null, String? databaseName = null) : CreationHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null, databaseName) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?;

public class CreationHandler<TDomainEntity, TIdentifier, TScope, TDocument>(CreationOptions<TIdentifier>? options = null, IMapper? mapper = null, String? databaseName = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?
{
    private const String Operation = "create";

    private static readonly Type DocumentType = typeof(TDocument);

    public override IEnumerable<TDomainEntity> Create(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        DocumentType.ThrowIfIdentifierMismatch<TIdentifier>();

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var documents = MapToDocuments(list);

        try
        {
            collection.InsertMany(scope, documents);
        }
        catch (MongoBulkWriteException<TDocument> exception) when (! scope.IsInTransaction)
        {
            SetInsertedIdentifiers(list, documents, exception);

            throw;
        }

        var identifiers = GetCreatedIdentifiers(documents);
        if (identifiers is not null)
            return list.Zip(identifiers, SetIdentifier).ToList();

        collection.DeleteMany(scope, GetInsertedDocumentsFilter(documents));

        throw new CreationException<TDomainEntity>();
    }

    public override async Task<IEnumerable<TDomainEntity>> Create(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        DocumentType.ThrowIfIdentifierMismatch<TIdentifier>();

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var documents = MapToDocuments(list);

        try
        {
            await collection.InsertManyAsync(scope, documents, cancellationToken: cancellationToken);
        }
        catch (MongoBulkWriteException<TDocument> exception) when (! scope.IsInTransaction)
        {
            SetInsertedIdentifiers(list, documents, exception);

            throw;
        }

        var identifiers = GetCreatedIdentifiers(documents);
        if (identifiers is not null)
            return list.Zip(identifiers, SetIdentifier).ToList();

        await collection.DeleteManyAsync(scope, GetInsertedDocumentsFilter(documents), cancellationToken: CancellationToken.None);

        throw new CreationException<TDomainEntity>();
    }

    protected override TIdentifier? DoCreate(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DocumentType.ThrowIfIdentifierMismatch<TIdentifier>();

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var document = MapToData(entity) ?? throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);

        ThrowIfIdentifierOmitted(document);

        collection.InsertOne(scope, document);

        var identifier = document.GetIdentifier<TDocument, TIdentifier>();
        if (IsIdentifierSet(identifier))
            return identifier;

        collection.DeleteOne(scope, GetIdentifierFilter(identifier));

        return default;
    }

    protected override async Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DocumentType.ThrowIfIdentifierMismatch<TIdentifier>();

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var document = MapToData(entity) ?? throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);

        ThrowIfIdentifierOmitted(document);

        await collection.InsertOneAsync(scope, document, cancellationToken: cancellationToken);

        var identifier = document.GetIdentifier<TDocument, TIdentifier>();
        if (IsIdentifierSet(identifier))
            return identifier;

        await collection.DeleteOneAsync(scope, GetIdentifierFilter(identifier), cancellationToken: CancellationToken.None);

        return default;
    }

    private IReadOnlyList<TIdentifier>? GetCreatedIdentifiers(IEnumerable<TDocument> documents)
    {
        var identifiers = new List<TIdentifier>();

        foreach (var document in documents)
        {
            var identifier = document.GetIdentifier<TDocument, TIdentifier>();
            if (! IsIdentifierSet(identifier))
                return null;

            identifiers.Add(identifier);
        }

        return identifiers;
    }

    private static FilterDefinition<TDocument> GetIdentifierFilter(TIdentifier? identifier)
    {
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();

        return Builders<TDocument>.Filter.Eq(field, identifier);
    }

    private static FilterDefinition<TDocument> GetInsertedDocumentsFilter(IEnumerable<TDocument> documents)
    {
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();
        var identifiers = documents.Select(t => t.GetIdentifier<TDocument, TIdentifier>()).Distinct();

        return Builders<TDocument>.Filter.In(field, identifiers);
    }

    private IReadOnlyList<TDocument> MapToDocuments(IReadOnlyCollection<TDomainEntity> entities)
    {
        var documents = MapToDataCollection(entities)?.ToList();
        if (documents is null || documents.Count != entities.Count || documents.Any(t => t is null))
            throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);

        foreach (var document in documents)
            ThrowIfIdentifierOmitted(document);

        return documents;
    }

    private static TDomainEntity SetIdentifier(TDomainEntity entity, TIdentifier identifier)
    {
        entity.Identifier = identifier;

        return entity;
    }

    private void SetInsertedIdentifiers(IEnumerable<TDomainEntity> entities, IEnumerable<TDocument> documents, MongoBulkWriteException<TDocument> exception)
    {
        if (exception.Result is not { IsAcknowledged: true } result)
            return;

        foreach (var (entity, document) in entities.Zip(documents).Take((Int32) result.InsertedCount))
        {
            var identifier = document.GetIdentifier<TDocument, TIdentifier>();
            if (IsIdentifierSet(identifier))
                SetIdentifier(entity, identifier);
        }
    }

    private static void ThrowIfIdentifierOmitted(TDocument document)
    {
        if (! document.OmitsIdentifier())
            return;

        throw new CreationException<TDomainEntity>(new InvalidOperationException($"The identifier of '{DocumentType.Name}' is unset and its mapping leaves it out of the document, so the server would generate one that can't be read back. Set it before creating the entity, or give the member an identifier generator."));
    }
}
