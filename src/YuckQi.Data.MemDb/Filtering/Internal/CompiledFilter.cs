using YuckQi.Data.Filtering;
using YuckQi.Data.MemDb.Filtering.Internal.Extensions;

namespace YuckQi.Data.MemDb.Filtering.Internal;

internal sealed class CompiledFilter<T>
{
    private readonly FilterCriteria[] _criteria;

    public Func<T, Boolean> Predicate { get; }

    public CompiledFilter(IReadOnlyCollection<FilterCriteria> criteria, StringComparison comparison)
    {
        _criteria = [.. criteria];

        Predicate = _criteria.ToPredicate<T>(comparison);
    }

    public Boolean IsFor(IReadOnlyCollection<FilterCriteria> criteria)
    {
        return _criteria.SequenceEqual(criteria);
    }
}
