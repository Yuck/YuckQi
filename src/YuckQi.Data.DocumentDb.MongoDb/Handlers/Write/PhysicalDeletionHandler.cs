using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Exceptions;
using YuckQi.Data.DocumentDb.MongoDb.Extensions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.Handlers.Write;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope>(String? databaseName = null) : PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, databaseName) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, String? databaseName = null) : PhysicalDeletionHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?
{
    private const String Operation = "delete";

    private static readonly Type DocumentType = typeof(TDocument);

    protected override Boolean DoDelete(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = GetIdentifierFilter(entity);
        var result = collection.DeleteOne(scope, filter);

        return ! result.IsAcknowledged || result.DeletedCount > 0;
    }

    protected override async Task<Boolean> DoDelete(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = GetIdentifierFilter(entity);
        var result = await collection.DeleteOneAsync(scope, filter, cancellationToken: cancellationToken);

        return ! result.IsAcknowledged || result.DeletedCount > 0;
    }

    private FilterDefinition<TDocument> GetIdentifierFilter(TDomainEntity entity)
    {
        var document = MapToData(entity) ?? throw new DocumentMappingException<TDomainEntity, TDocument>(Operation);
        var field = DocumentType.GetIdentifierFieldDefinition<TDocument, TIdentifier>();
        var identifier = document.GetIdentifier<TDocument, TIdentifier>();
        if (! EqualityComparer<TIdentifier>.Default.Equals(entity.Identifier, identifier))
            throw new DocumentMappingException<TDomainEntity, TDocument>(Operation, entity.Identifier, identifier);

        return Builders<TDocument>.Filter.Eq(field, identifier);
    }
}
