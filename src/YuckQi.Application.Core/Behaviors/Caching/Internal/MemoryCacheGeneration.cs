using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using YuckQi.Application.Core.Behaviors.Caching.Internal.Abstract;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class MemoryCacheGeneration(IMemoryCache cache) : CacheGenerationBase<MemoryCacheGenerationToken>
{
    private static readonly Lock CreationLock = new();

    private static readonly MemoryCacheEntryOptions TokenOptions = CreateTokenOptions();

    protected override ValueTask<MemoryCacheGenerationToken?> CreateTokenAsync(String generationKey, String value, CancellationToken cancellationToken)
    {
        lock (CreationLock)
        {
            var existing = GetToken(generationKey);
            if (existing is not null)
                return ValueTask.FromResult<MemoryCacheGenerationToken?>(existing);

            var created = new MemoryCacheGenerationToken(value);

            cache.Set(generationKey, created, TokenOptions);

            if (! ReferenceEquals(GetToken(generationKey), created))
                return ValueTask.FromResult<MemoryCacheGenerationToken?>(null);

            return ValueTask.FromResult<MemoryCacheGenerationToken?>(created);
        }
    }

    protected override IChangeToken GetExpirationToken(MemoryCacheGenerationToken token)
    {
        return token.ChangeToken;
    }

    protected override ValueTask<MemoryCacheGenerationToken?> GetTokenAsync(String generationKey, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult(GetToken(generationKey));
    }

    protected override String GetTokenValue(MemoryCacheGenerationToken token)
    {
        return token.Value;
    }

    protected override ValueTask RemoveAsync(String key, CancellationToken cancellationToken)
    {
        cache.Remove(key);

        return ValueTask.CompletedTask;
    }

    protected override ValueTask RemoveGenerationAsync(String generationKey, MemoryCacheGenerationToken token, CancellationToken cancellationToken)
    {
        cache.Remove(generationKey);
        token.Expire();

        return ValueTask.CompletedTask;
    }

    private static MemoryCacheEntryOptions CreateTokenOptions()
    {
        var options = new MemoryCacheEntryOptions { Priority = CacheItemPriority.NeverRemove, Size = 1 };

        options.RegisterPostEvictionCallback(OnTokenEvicted);

        return options;
    }

    private MemoryCacheGenerationToken? GetToken(String generationKey)
    {
        if (! cache.TryGetValue(generationKey, out var value))
            return null;
        if (value is not MemoryCacheGenerationToken token)
            return null;

        return token;
    }

    private static void OnTokenEvicted(Object key, Object? value, EvictionReason reason, Object? state)
    {
        if (value is MemoryCacheGenerationToken token)
            token.Expire();
    }
}
