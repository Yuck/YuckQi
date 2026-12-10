using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Exceptions;
using YuckQi.Application.Core.Behaviors.Caching.Internal;

namespace YuckQi.Application.Core.Behaviors.Caching;

public class MemoryCacheInvalidationBehavior<TRequest, TResponse>(IMemoryCache cache, ICacheDependencyGraph dependencyGraph, ILogger<MemoryCacheInvalidationBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse> where TRequest : IMessage where TResponse : IHasCacheInvalidationKeys
{
    public async ValueTask<TResponse> Handle(TRequest request, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await next(request, cancellationToken);

        var type = typeof(TResponse).Name;
        var keys = GetInvalidationKeys(response, type, stopwatch);
        var generation = new MemoryCacheGeneration(cache);
        foreach (var key in keys)
        {
            var cacheKey = (String) key;
            if (String.IsNullOrWhiteSpace(cacheKey))
                continue;

            try
            {
                await generation.InvalidateAsync(cacheKey, CancellationToken.None);

                logger.LogInformation("Memory cache invalidated for '{type}' with key '{key}' ({elapsed:g} elapsed).", type, cacheKey, stopwatch.Elapsed);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Memory cache invalidation failed for '{type}' with key '{key}' ({elapsed:g} elapsed).", type, cacheKey, stopwatch.Elapsed);
            }
        }

        return response;
    }

    private IReadOnlyCollection<CacheKey> GetInvalidationKeys(TResponse response, String type, Stopwatch stopwatch)
    {
        var seeds = default(IReadOnlySet<CacheKey>);
        if (response is null)
            return [];

        try
        {
            seeds = response.CacheKeys;
            if (seeds is null)
                return [];

            var expanded = dependencyGraph.GetExpandedCacheKeys(seeds);
            if (expanded is null)
                return seeds;

            return expanded;
        }
        catch (CacheDependencyExpansionException exception)
        {
            logger.LogWarning(exception, "Memory cache dependency expansion partially failed for '{type}'; invalidating the keys that could be expanded ({elapsed:g} elapsed).", type, stopwatch.Elapsed);

            return exception.ExpandedCacheKeys;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Memory cache dependency expansion failed for '{type}'; invalidating seed keys only ({elapsed:g} elapsed).", type, stopwatch.Elapsed);

            if (seeds is null)
                return [];

            return seeds;
        }
    }
}
