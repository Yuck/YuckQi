using Microsoft.EntityFrameworkCore;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.EntityFramework.Filtering.Extensions;
using YuckQi.Data.Sql.EntityFramework.Internal.Extensions;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope> : SearchHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity> where TDomainEntity : class, IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext?;

public class SearchHandler<TDomainEntity, TIdentifier, TScope, TRecord>(IMapper? mapper = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext? where TRecord : class
{
    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var total = scope.Set<TRecord>().AsQueryable().Where(predicate).Count();

        return total;
    }

    protected override async Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var total = await scope.Set<TRecord>().AsQueryable().Where(predicate).CountAsync(cancellationToken);

        return total;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var query = OrderBy(scope.Set<TRecord>().AsQueryable().Where(predicate), sort, scope);
        var records = query.Skip(page.GetOffset()).Take(page.PageSize).ToList();
        var entities = MapToEntityCollection(ToResults(scope, scope.ExceptDeleted(records)));

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var predicate = parameters.ToPredicate<TRecord>(scope.Model);
        var query = OrderBy(scope.Set<TRecord>().AsQueryable().Where(predicate), sort, scope);
        var records = await query.Skip(page.GetOffset()).Take(page.PageSize).ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(ToResults(scope, scope.ExceptDeleted(records)));

        return entities;
    }

    private static IQueryable<TRecord> OrderBy(IQueryable<TRecord> query, IReadOnlyList<SortCriteria> sort, DbContext context)
    {
        ArgumentNullException.ThrowIfNull(sort);

        var key = context.Model.FindEntityType(typeof(TRecord))?.FindPrimaryKey();
        var names = key?.Properties.Select(t => t.Name).Where(name => ! sort.Any(t => String.Equals(t.Expression, name, StringComparison.OrdinalIgnoreCase))).ToList() ?? [];
        if (names.Count == 0)
            return query.OrderBy(sort);

        if (sort.Count > 0)
            return ThenBy((IOrderedQueryable<TRecord>) query.OrderBy(sort), names);

        return ThenBy(query.OrderBy(t => EF.Property<Object>(t, names[0])), names.Skip(1));
    }

    private static IQueryable<TRecord> ThenBy(IOrderedQueryable<TRecord> query, IEnumerable<String> names)
    {
        return names.Aggregate(query, (current, name) => current.ThenBy(t => EF.Property<Object>(t, name)));
    }

    private List<TRecord> ToResults(DbContext context, List<TRecord> records)
    {
        return typeof(TDomainEntity).IsAssignableFrom(typeof(TRecord)) ? context.ToUntracked(records) : records;
    }
}
