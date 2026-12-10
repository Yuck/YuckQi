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
            return new CacheStorageKey(GetUnstructuredKey(key), false, []);

        var (resourceToken, isNewResource) = await GetOrCreateTokenAsync(GetGenerationKey(CacheKeyFactory.Create(parts.Resource)), null, cancellationToken);
        if (resourceToken is null)
            return null;

        if (parts.Identifier is null || parts.Parameters.Count == 0)
            return new CacheStorageKey(GetStorageKey(key, resourceToken), isNewResource, [.. GetExpirationTokens(resourceToken)]);

        var (identifierToken, isNewIdentifier) = await GetOrCreateTokenAsync(GetGenerationKey(CacheKeyFactory.Create(parts.Resource, parts.Identifier)), resourceToken, cancellationToken);
        if (identifierToken is null)
            return null;

        return new CacheStorageKey(GetStorageKey(key, resourceToken, identifierToken), isNewResource || isNewIdentifier, [.. GetExpirationTokens(resourceToken), .. GetExpirationTokens(identifierToken)]);
    }

    public async ValueTask InvalidateAsync(String key, CancellationToken cancellationToken)
    {
        if (! CacheKeyFactory.TryParse(key, out var parts))
        {
            await RemoveAsync(GetUnstructuredKey(key), cancellationToken);
            await RemoveAsync(key, cancellationToken);

            return;
        }

        var generationKey = GetGenerationKey(CacheKeyFactory.Create(parts.Resource));
        var token = await GetTokenAsync(generationKey, cancellationToken);
        if (token is not null && parts.Identifier is null)
        {
            await RemoveGenerationAsync(generationKey, token, cancellationToken);
            await RemoveAsync(GetStorageKey(key, token), cancellationToken);
        }
        else if (token is not null && parts.Identifier is not null)
        {
            await InvalidateIdentifierAsync(key, parts, CacheKeyFactory.Create(parts.Resource, parts.Identifier), token, cancellationToken);
        }

        await RemoveAsync(key, cancellationToken);
    }

    protected abstract ValueTask<TToken?> CreateTokenAsync(String generationKey, String value, TToken? parent, CancellationToken cancellationToken);

    protected virtual IEnumerable<IChangeToken> GetExpirationTokens(TToken token)
    {
        return [];
    }

    protected abstract ValueTask<TToken?> GetTokenAsync(String generationKey, CancellationToken cancellationToken);

    protected abstract String GetTokenValue(TToken token);

    protected abstract ValueTask RemoveAsync(String key, CancellationToken cancellationToken);

    protected virtual ValueTask RemoveGenerationAsync(String generationKey, TToken token, CancellationToken cancellationToken)
    {
        return RemoveAsync(generationKey, cancellationToken);
    }

    private static String GetGenerationKey(CacheKey key)
    {
        return $"{GenerationPrefix}{key}";
    }

    private async ValueTask<(TToken? Token, Boolean IsNew)> GetOrCreateTokenAsync(String generationKey, TToken? parent, CancellationToken cancellationToken)
    {
        var existing = await GetTokenAsync(generationKey, cancellationToken);
        if (existing is not null)
            return (existing, false);

        var created = await CreateTokenAsync(generationKey, Guid.NewGuid().ToString("N"), parent, cancellationToken);

        return (created, true);
    }

    private String GetStorageKey(String key, params IEnumerable<TToken> tokens)
    {
        return String.Join(CacheKeyFactory.GenerationSeparator, [key, .. tokens.Select(GetTokenValue)]);
    }

    private static String GetUnstructuredKey(String key)
    {
        return $"{UnstructuredPrefix}{key}";
    }

    private async ValueTask InvalidateIdentifierAsync(String key, CacheKeyParts parts, CacheKey identifierKey, TToken resourceToken, CancellationToken cancellationToken)
    {
        var generationKey = GetGenerationKey(identifierKey);
        var token = await GetTokenAsync(generationKey, cancellationToken);
        if (token is not null)
            await RemoveGenerationAsync(generationKey, token, cancellationToken);
        if (token is not null && parts.Parameters.Count > 0)
            await RemoveAsync(GetStorageKey(key, resourceToken, token), cancellationToken);

        await RemoveAsync(GetStorageKey(identifierKey, resourceToken), cancellationToken);
    }
}
