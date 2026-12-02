using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using YuckQi.Application.Core.Behaviors.Caching.Internal.Abstract;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class DistributedCacheGeneration(IDistributedCache cache) : CacheGenerationBase<String>
{
    protected override async ValueTask<String?> CreateTokenAsync(String generationKey, String value, CancellationToken cancellationToken)
    {
        await cache.SetAsync(generationKey, Encoding.UTF8.GetBytes(value), new DistributedCacheEntryOptions(), cancellationToken);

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
