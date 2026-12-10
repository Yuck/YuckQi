using System.Linq.Expressions;
using YuckQi.Data.Extensions;
using YuckQi.Data.Filtering;
using YuckQi.Data.Filtering.Extensions;
using YuckQi.Data.Handlers.Read.Abstract.Interfaces;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Handlers.Read.Abstract;

public abstract class SearchHandlerBase<TDomainEntity, TIdentifier, TScope>(IMapper? mapper = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope, TDomainEntity>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier>;

public abstract class SearchHandlerBase<TDomainEntity, TIdentifier, TScope, TData>(IMapper? mapper = null) : HandlerBase<TDomainEntity, TData>(mapper), ISearchHandler<TDomainEntity, TIdentifier, TScope?> where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier>
{
    protected virtual Int32 MaximumPageSize => Int32.MaxValue;

    public IPage<TDomainEntity> Search(Expression<Func<TDomainEntity, Boolean>> expression, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Search(expression.ToFilterExpressions().ToFilterCriteria<TDomainEntity, TDomainEntity>(null), page, sort, scope);
    }

    public Task<IPage<TDomainEntity>> Search(Expression<Func<TDomainEntity, Boolean>> expression, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Search(expression.ToFilterExpressions().ToFilterCriteria<TDomainEntity, TDomainEntity>(null), page, sort, scope, cancellationToken);
    }

    public IPage<TDomainEntity> Search(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ThrowIfInvalid(parameters);
        ThrowIfInvalid(sort);
        page.ThrowIfInvalid(MaximumPageSize);

        return DoSearchPage(parameters, page, sort, scope);
    }

    public async Task<IPage<TDomainEntity>> Search(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ThrowIfInvalid(parameters);
        ThrowIfInvalid(sort);
        page.ThrowIfInvalid(MaximumPageSize);

        return await DoSearchPage(parameters, page, sort, scope, cancellationToken);
    }

    public IPage<TDomainEntity> Search(Object parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        return Search(parameters.ToFilterCollection(), page, sort, scope);
    }

    public Task<IPage<TDomainEntity>> Search(Object parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        return Search(parameters.ToFilterCollection(), page, sort, scope, cancellationToken);
    }

    protected abstract Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope);

    protected abstract Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken);

    protected abstract IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope);

    protected abstract Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken);

    protected virtual IPage<TDomainEntity> DoSearchPage(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        var entities = DoSearch(parameters, page, sort, scope);
        var total = DoCount(parameters, scope);

        return new Page<TDomainEntity>(entities, total, page.PageNumber, page.PageSize);
    }

    protected virtual async Task<IPage<TDomainEntity>> DoSearchPage(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        var entities = await DoSearch(parameters, page, sort, scope, cancellationToken);
        var total = await DoCount(parameters, scope, cancellationToken);

        return new Page<TDomainEntity>(entities, total, page.PageNumber, page.PageSize);
    }
}
