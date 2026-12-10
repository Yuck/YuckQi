using Microsoft.Extensions.Primitives;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed record CacheStorageKey(String Value, Boolean IsNew, IReadOnlyCollection<IChangeToken> ExpirationTokens);
