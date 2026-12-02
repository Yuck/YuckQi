using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Exceptions;
using YuckQi.Application.Core.Behaviors.Caching.Internal;

namespace YuckQi.Application.Core.Behaviors.Caching;

public class DistributedCacheInvalidationBehavior<TRequest, TResponse>(IDistributedCache cache, ICacheDependencyGraph dependencyGraph, ILogger<DistributedCacheInvalidationBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse> where TRequest : IMessage where TResponse : IHasCacheInvalidationKeys
{
    public async ValueTask<TResponse> Handle(TRequest request, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await next(request, cancellationToken);

        var type = typeof(TResponse).Name;
        var keys = GetInvalidationKeys(response, type, stopwatch);
        var generation = new DistributedCacheGeneration(cache);
        foreach (var key in keys)
        {
            if (String.IsNullOrWhiteSpace(key))
                continue;

            try
            {
                await generation.InvalidateAsync(key, cancellationToken);

                logger.LogInformation("Distributed cache invalidated for '{type}' with key '{key}' ({elapsed:g} elapsed).", type, key, stopwatch.Elapsed);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Distributed cache invalidation failed for '{type}' with key '{key}' ({elapsed:g} elapsed).", type, key, stopwatch.Elapsed);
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
            logger.LogWarning(exception, "Distributed cache dependency expansion partially failed for '{type}'; invalidating the keys that could be expanded ({elapsed:g} elapsed).", type, stopwatch.Elapsed);

            return exception.ExpandedCacheKeys;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Distributed cache dependency expansion failed for '{type}'; invalidating seed keys only ({elapsed:g} elapsed).", type, stopwatch.Elapsed);

            if (seeds is null)
                return [];

            return seeds;
        }
    }
}
