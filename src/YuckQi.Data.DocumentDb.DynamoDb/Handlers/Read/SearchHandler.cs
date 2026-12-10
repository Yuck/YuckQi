using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read.Options;
using YuckQi.Data.DocumentDb.DynamoDb.Internal;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope>(DynamoDBEntryConversion? conversion = null, ReadOptions? options = null) : SearchHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, conversion, options) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?;

public class SearchHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, DynamoDBEntryConversion? conversion = null, ReadOptions? options = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDynamoDBContext?
{
    private readonly DynamoDBEntryConversion _conversion = conversion ?? DynamoDBEntryConversion.V1;
    private readonly ReadOptions _options = options ?? new ReadOptions();
    private PendingCount? _pending;

    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var task = Task.Run(async () => await DoCount(parameters, scope, CancellationToken.None));
        var result = task.GetAwaiter().GetResult();

        return result;
    }

    protected override Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var pending = Interlocked.Exchange(ref _pending, null);
        if (pending is not null && pending.IsFor(parameters))
            return Task.FromResult(pending.Count);

        var search = new TableSearch(scope, scope.GetTargetTable<TDocument>(), typeof(TDocument), parameters, _conversion, _options);

        return search.Count(cancellationToken);
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var task = Task.Run(async () => await DoSearch(parameters, page, sort, scope, CancellationToken.None));
        var result = task.GetAwaiter().GetResult();

        return result;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var search = new TableSearch(scope, scope.GetTargetTable<TDocument>(), typeof(TDocument), parameters, _conversion, _options);
        var documents = await search.GetDocuments(cancellationToken);
        var sorted = scope.FromDocuments<TDocument>(documents).AsQueryable().OrderBy(sort);
        var paged = sorted.Skip(page.GetOffset()).Take(page.PageSize).ToList();
        var entities = MapToEntityCollection(paged);

        Volatile.Write(ref _pending, new PendingCount(parameters, documents.Count));

        return entities;
    }
}
