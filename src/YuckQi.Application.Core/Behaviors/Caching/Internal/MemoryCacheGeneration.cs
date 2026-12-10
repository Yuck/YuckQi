using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using YuckQi.Application.Core.Behaviors.Caching.Internal.Abstract;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class MemoryCacheGeneration(IMemoryCache cache, TimeSpan? duration = null) : CacheGenerationBase<MemoryCacheGenerationToken>
{
    private static readonly Lock CreationLock = new();

    private static readonly MemoryCacheEntryOptions ResourceTokenOptions = CreateTokenOptions(CacheItemPriority.NeverRemove);

    protected override ValueTask<MemoryCacheGenerationToken?> CreateTokenAsync(String generationKey, String value, MemoryCacheGenerationToken? parent, CancellationToken cancellationToken)
    {
        lock (CreationLock)
        {
            var existing = GetToken(generationKey);
            if (existing is not null)
                return ValueTask.FromResult<MemoryCacheGenerationToken?>(existing);

            var created = new MemoryCacheGenerationToken(value);

            cache.Set(generationKey, created, parent is null ? ResourceTokenOptions : CreateIdentifierTokenOptions(parent));

            if (! ReferenceEquals(GetToken(generationKey), created))
                return ValueTask.FromResult<MemoryCacheGenerationToken?>(null);

            return ValueTask.FromResult<MemoryCacheGenerationToken?>(created);
        }
    }

    protected override IEnumerable<IChangeToken> GetExpirationTokens(MemoryCacheGenerationToken token)
    {
        return [token.ChangeToken];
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

    private MemoryCacheEntryOptions CreateIdentifierTokenOptions(MemoryCacheGenerationToken parent)
    {
        var options = CreateTokenOptions(CacheItemPriority.Normal);

        options.AddExpirationToken(parent.ChangeToken);

        if (duration.HasValue)
            options.SetSlidingExpiration(duration.Value);

        return options;
    }

    private static MemoryCacheEntryOptions CreateTokenOptions(CacheItemPriority priority)
    {
        var options = new MemoryCacheEntryOptions { Priority = priority, Size = 1 };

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
