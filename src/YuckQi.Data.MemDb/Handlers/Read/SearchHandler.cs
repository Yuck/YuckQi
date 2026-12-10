using System.Collections.Concurrent;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.MemDb.Filtering.Internal;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;

namespace YuckQi.Data.MemDb.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope>(ConcurrentDictionary<TIdentifier, TDomainEntity> entities, StringComparison containsComparison) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?> where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier>
{
    private static readonly IComparer<TIdentifier?> IdentifierComparer = GetIdentifierComparer();

    private readonly StringComparison _containsComparison = Enum.IsDefined(containsComparison) ? containsComparison : throw new ArgumentOutOfRangeException(nameof(containsComparison));

    private readonly ObjectCopier _copier = new();

    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _entities = entities ?? throw new ArgumentNullException(nameof(entities));

    private CompiledFilter<TDomainEntity>? _pending;

    public SearchHandler(ConcurrentDictionary<TIdentifier, TDomainEntity> entities) : this(entities, StringComparison.OrdinalIgnoreCase) { }

    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        var filter = TakePendingFilter(parameters);
        var count = _entities.Values.Count(filter.Predicate);

        return count;
    }

    protected override Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoCount(parameters, scope));
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        var filter = new CompiledFilter<TDomainEntity>(parameters, _containsComparison);
        var filtered = _entities.Values.Where(filter.Predicate).OrderBy(t => t.Identifier, IdentifierComparer);
        var sorted = filtered.AsQueryable().OrderBy(sort);
        var paged = sorted.Skip(page.GetOffset()).Take(page.PageSize);

        Volatile.Write(ref _pending, filter);

        return [.. paged.Select(t => _copier.Copy(t))];
    }

    protected override Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoSearch(parameters, page, sort, scope));
    }

    private static IComparer<TIdentifier?> GetIdentifierComparer()
    {
        if (StringComparer.Ordinal is IComparer<TIdentifier?> ordinal)
            return ordinal;

        var type = typeof(TIdentifier);
        if (typeof(IComparable).IsAssignableFrom(type) || typeof(IComparable<TIdentifier>).IsAssignableFrom(type))
            return Comparer<TIdentifier?>.Default;

        return Comparer<TIdentifier?>.Create((t, u) => String.CompareOrdinal(t?.ToString(), u?.ToString()));
    }

    private CompiledFilter<TDomainEntity> TakePendingFilter(IReadOnlyCollection<FilterCriteria> parameters)
    {
        var pending = Interlocked.Exchange(ref _pending, null);
        if (pending is not null && pending.IsFor(parameters))
            return pending;

        return new CompiledFilter<TDomainEntity>(parameters, _containsComparison);
    }
}
