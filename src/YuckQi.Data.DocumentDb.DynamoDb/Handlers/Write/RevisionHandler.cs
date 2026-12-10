using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.DocumentDb.DynamoDb.Internal;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(RevisionOptions? options = null) : RevisionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope, TDocument>(RevisionOptions? options = null, IMapper? mapper = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?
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

        var list = entities.Select(PreProcess).ToList();
        if (list.Count == 0)
            return list;

        var documents = list.Select(MapToDocument).ToList();
        var write = new TableWrite<TDocument>(scope);
        var repeated = write.FindRepeatedKey(documents);
        if (repeated is not null)
            throw new RevisionException<TDomainEntity, TIdentifier>(list[repeated.Value].Identifier, new InvalidOperationException("The key of the item occurs more than once in the batch."));

        var failed = await write.Revise(documents, cancellationToken);
        if (failed is not null)
            throw new RevisionException<TDomainEntity, TIdentifier>(list[failed.Value].Identifier);

        return list;
    }

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoRevise(entity, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var document = MapToDocument(entity);
        var write = new TableWrite<TDocument>(scope);

        return write.Revise(document, cancellationToken);
    }

    private TDocument MapToDocument(TDomainEntity entity)
    {
        return MapToData(entity) ?? throw new InvalidOperationException($"Failed to map {typeof(TDomainEntity).Name} entity to {typeof(TDocument).Name} document.");
    }
}
