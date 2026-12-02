using Microsoft.Extensions.Primitives;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal.Abstract;

internal abstract class CacheGenerationBase<TToken> where TToken : class
{
    private static readonly String GenerationPrefix = $"{CacheKeyFactory.GenerationSeparator}g{CacheKeyFactory.IdentifierSeparator}";
    private static readonly String UnstructuredPrefix = $"{CacheKeyFactory.GenerationSeparator}r{CacheKeyFactory.IdentifierSeparator}";

    public async ValueTask<CacheStorageKey?> GetStorageKeyAsync(String key, CancellationToken cancellationToken)
    {
        if (! CacheKeyFactory.TryParse(key, out var parts))
            return new CacheStorageKey(GetUnstructuredKey(key), false, null);

        var generationKey = GetGenerationKey(parts);
        var existing = await GetTokenAsync(generationKey, cancellationToken);
        if (existing is not null)
            return new CacheStorageKey(GetStorageKey(key, GetTokenValue(existing)), false, GetExpirationToken(existing));

        var created = await CreateTokenAsync(generationKey, Guid.NewGuid().ToString("N"), cancellationToken);
        if (created is null)
            return null;

        return new CacheStorageKey(GetStorageKey(key, GetTokenValue(created)), true, GetExpirationToken(created));
    }

    public async ValueTask InvalidateAsync(String key, CancellationToken cancellationToken)
    {
        if (! CacheKeyFactory.TryParse(key, out var parts))
        {
            await RemoveAsync(GetUnstructuredKey(key), cancellationToken);
            await RemoveAsync(key, cancellationToken);

            return;
        }

        var generationKey = GetGenerationKey(parts);
        var token = await GetTokenAsync(generationKey, cancellationToken);
        if (token is not null)
        {
            if (parts.Identifier is null)
                await RemoveGenerationAsync(generationKey, token, cancellationToken);

            await RemoveAsync(GetStorageKey(key, GetTokenValue(token)), cancellationToken);
        }

        await RemoveAsync(key, cancellationToken);
    }

    protected abstract ValueTask<TToken?> CreateTokenAsync(String generationKey, String value, CancellationToken cancellationToken);

    protected virtual IChangeToken? GetExpirationToken(TToken token)
    {
        return null;
    }

    protected abstract ValueTask<TToken?> GetTokenAsync(String generationKey, CancellationToken cancellationToken);

    protected abstract String GetTokenValue(TToken token);

    protected abstract ValueTask RemoveAsync(String key, CancellationToken cancellationToken);

    protected virtual ValueTask RemoveGenerationAsync(String generationKey, TToken token, CancellationToken cancellationToken)
    {
        return RemoveAsync(generationKey, cancellationToken);
    }

    private static String GetGenerationKey(CacheKeyParts parts)
    {
        return $"{GenerationPrefix}{(String) CacheKeyFactory.Create(parts.Resource)}";
    }

    private static String GetStorageKey(String key, String token)
    {
        return $"{key}{CacheKeyFactory.GenerationSeparator}{token}";
    }

    private static String GetUnstructuredKey(String key)
    {
        return $"{UnstructuredPrefix}{key}";
    }
}
