namespace YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Exceptions;

public sealed class CacheDependencyExpansionException : AggregateException
{
    public IReadOnlySet<CacheKey> ExpandedCacheKeys { get; }

    public CacheDependencyExpansionException(IReadOnlySet<CacheKey> expandedCacheKeys, IEnumerable<Exception> innerExceptions) : base("One or more cache dependency factories failed.", innerExceptions)
    {
        ArgumentNullException.ThrowIfNull(expandedCacheKeys);

        ExpandedCacheKeys = expandedCacheKeys;
    }
}
