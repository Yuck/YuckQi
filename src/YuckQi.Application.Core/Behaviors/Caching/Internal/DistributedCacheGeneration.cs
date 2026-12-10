using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using YuckQi.Application.Core.Behaviors.Caching.Internal.Abstract;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class DistributedCacheGeneration(IDistributedCache cache, TimeSpan? duration = null) : CacheGenerationBase<String>
{
    protected override async ValueTask<String?> CreateTokenAsync(String generationKey, String value, String? parent, CancellationToken cancellationToken)
    {
        var options = new DistributedCacheEntryOptions();
        if (parent is not null && duration.HasValue)
            options.SetSlidingExpiration(duration.Value);

        await cache.SetAsync(generationKey, Encoding.UTF8.GetBytes(value), options, cancellationToken);

        return value;
    }

    protected override async ValueTask<String?> GetTokenAsync(String generationKey, CancellationToken cancellationToken)
    {
        var bytes = await cache.GetAsync(generationKey, cancellationToken);
        if (bytes is not { Length: > 0 })
            return null;

        return Encoding.UTF8.GetString(bytes);
    }

    protected override String GetTokenValue(String token)
    {
        return token;
    }

    protected override async ValueTask RemoveAsync(String key, CancellationToken cancellationToken)
    {
        await cache.RemoveAsync(key, cancellationToken);
    }
}
