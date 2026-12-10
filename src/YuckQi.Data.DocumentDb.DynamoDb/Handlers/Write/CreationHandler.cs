using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.DocumentDb.DynamoDb.Internal;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(CreationOptions<TIdentifier>? options = null) : CreationHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?;

public class CreationHandler<TDomainEntity, TIdentifier, TScope, TDocument>(CreationOptions<TIdentifier>? options = null, IMapper? mapper = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?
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

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        foreach (var entity in list)
            ThrowIfIdentifierUnset(entity);

        var documents = list.Select(MapToDocument).ToList();
        var write = new TableWrite<TDocument>(scope);
        var repeated = write.FindRepeatedKey(documents);
        if (repeated is not null)
            throw new CreationException<TDomainEntity>(new InvalidOperationException($"The key of the item with identifier '{list[repeated.Value].Identifier}' occurs more than once in the batch."));

        var existing = await write.Create(documents, cancellationToken);
        if (existing is not null)
            throw new CreationException<TDomainEntity>(new InvalidOperationException($"An item with the key of identifier '{list[existing.Value].Identifier}' already exists."));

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

        ThrowIfIdentifierUnset(entity);

        var document = MapToDocument(entity);
        var write = new TableWrite<TDocument>(scope);
        if (! await write.Create(document, cancellationToken))
            throw new CreationException<TDomainEntity>(new InvalidOperationException($"An item with the key of identifier '{entity.Identifier}' already exists."));

        return entity.Identifier;
    }

    private TDocument MapToDocument(TDomainEntity entity)
    {
        return MapToData(entity) ?? throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entity to {typeof(TDocument).Name} document.");
    }

    private void ThrowIfIdentifierUnset(TDomainEntity entity)
    {
        if (! IsIdentifierSet(entity.Identifier))
            throw new InvalidOperationException("Entity identifier must be set.");
    }
}
