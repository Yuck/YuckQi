using Microsoft.EntityFrameworkCore;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sql.EntityFramework.Filtering.Extensions;
using YuckQi.Data.Sql.EntityFramework.Internal;
using YuckQi.Data.Sql.EntityFramework.Internal.Extensions;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope> : RetrievalHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity> where TDomainEntity : class, IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext?;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope, TRecord>(IMapper? mapper = null) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext? where TRecord : class
{
    private readonly KeyValueConverter _keyValueConverter = new();

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = scope.Set<TRecord>().Find(_keyValueConverter.GetKeyValues<TRecord>(scope, identifier));
        var entity = MapToEntity(ToResult(scope, scope.ExceptDeleted(record)));

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = await scope.Set<TRecord>().FindAsync(_keyValueConverter.GetKeyValues<TRecord>(scope, identifier), cancellationToken);
        var entity = MapToEntity(ToResult(scope, scope.ExceptDeleted(record)));

        return entity;
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var record = scope.Set<TRecord>().AsQueryable().Where(predicate).SingleOrDefault();
        var entity = MapToEntity(ToResult(scope, scope.ExceptDeleted(record)));

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var record = await scope.Set<TRecord>().AsQueryable().Where(predicate).SingleOrDefaultAsync(cancellationToken);
        var entity = MapToEntity(ToResult(scope, scope.ExceptDeleted(record)));

        return entity;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var records = scope.Set<TRecord>().AsQueryable().Where(predicate).ToList();
        var entities = MapToEntityCollection(ToResults(scope, scope.ExceptDeleted(records)));

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var records = await scope.Set<TRecord>().AsQueryable().Where(predicate).ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(ToResults(scope, scope.ExceptDeleted(records)));

        return entities;
    }

    private TRecord? ToResult(DbContext context, TRecord? record)
    {
        return record is TDomainEntity ? context.ToUntracked(record) : record;
    }

    private List<TRecord> ToResults(DbContext context, List<TRecord> records)
    {
        return typeof(TDomainEntity).IsAssignableFrom(typeof(TRecord)) ? context.ToUntracked(records) : records;
    }
}
