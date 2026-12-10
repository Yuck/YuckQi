using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Extensions;
using YuckQi.Data.DocumentDb.MongoDb.Filtering.Extensions;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope>(String? databaseName = null) : RetrievalHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, databaseName) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, String? databaseName = null) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?
{
    private static readonly Type DocumentType = typeof(TDocument);

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();
        var filter = Builders<TDocument>.Filter.Eq(field, identifier);
        using var cursor = collection.FindSync(scope, filter, GetSingleDocumentOptions());
        var document = cursor.ToList().SingleOrDefault();
        var entity = MapToEntity(document);

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();
        var filter = Builders<TDocument>.Filter.Eq(field, identifier);
        using var cursor = await collection.FindAsync(scope, filter, GetSingleDocumentOptions(), cancellationToken);
        var documents = await cursor.ToListAsync(cancellationToken);
        var document = documents.SingleOrDefault();
        var entity = MapToEntity(document);

        return entity;
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        using var cursor = collection.FindSync(scope, filter, GetSingleDocumentOptions());
        var document = cursor.ToList().SingleOrDefault();
        var entity = MapToEntity(document);

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        using var cursor = await collection.FindAsync(scope, filter, GetSingleDocumentOptions(), cancellationToken);
        var documents = await cursor.ToListAsync(cancellationToken);
        var document = documents.SingleOrDefault();
        var entity = MapToEntity(document);

        return entity;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        using var cursor = collection.FindSync(scope, filter);
        var documents = cursor.ToList();
        var entities = MapToEntityCollection(documents);

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        using var cursor = await collection.FindAsync(scope, filter, cancellationToken: cancellationToken);
        var documents = await cursor.ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(documents);

        return entities;
    }

    private static FindOptions<TDocument> GetSingleDocumentOptions()
    {
        return new FindOptions<TDocument> { Limit = 2 };
    }
}
