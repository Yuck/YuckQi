using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope>(Func<TIdentifier, Primitive> hashKeyValueFactory, Func<TIdentifier, Primitive>? rangeKeyValueFactory = null, DynamoDBEntryConversion? conversion = null) : RetrievalHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(hashKeyValueFactory, rangeKeyValueFactory, null, conversion) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope, TDocument>(Func<TIdentifier, Primitive> hashKeyValueFactory, Func<TIdentifier, Primitive>? rangeKeyValueFactory = null, IMapper? mapper = null, DynamoDBEntryConversion? conversion = null) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?
{
    private readonly DynamoDBEntryConversion _conversion = conversion ?? DynamoDBEntryConversion.V1;

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var task = Task.Run(async () => await DoGet(identifier, scope, CancellationToken.None));
        var result = task.GetAwaiter().GetResult();

        return result;
    }

    protected override async Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var table = scope.GetTargetTable<TDocument>();
        var hashKey = hashKeyValueFactory(identifier);
        var rangeKey = rangeKeyValueFactory?.Invoke(identifier);
        var result = rangeKey is not null
                         ? await table.GetItemAsync(hashKey, rangeKey, cancellationToken)
                         : await table.GetItemAsync(hashKey, cancellationToken);
        if (result is null)
            return default;

        var document = scope.FromDocument<TDocument>(result);
        var entity = MapToEntity(document);

        return entity;
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var task = Task.Run(async () => await DoGet(parameters, scope, CancellationToken.None));
        var result = task.GetAwaiter().GetResult();

        return result;
    }

    protected override async Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var search = new TableSearch(scope.GetTargetTable<TDocument>(), typeof(TDocument), parameters, _conversion);
        var documents = await search.GetDocuments(2, cancellationToken);
        var document = scope.FromDocuments<TDocument>(documents).SingleOrDefault();
        var entity = MapToEntity(document);

        return entity;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var task = Task.Run(async () => await DoGetList(parameters, scope, CancellationToken.None));
        var result = task.GetAwaiter().GetResult();

        return result;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var search = new TableSearch(scope.GetTargetTable<TDocument>(), typeof(TDocument), parameters, _conversion);
        var documents = await search.GetDocuments(cancellationToken);
        var entities = MapToEntityCollection(scope.FromDocuments<TDocument>(documents));

        return entities;
    }
}
