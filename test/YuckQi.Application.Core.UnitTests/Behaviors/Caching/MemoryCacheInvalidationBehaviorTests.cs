using Mediator;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

namespace YuckQi.Application.Core.UnitTests.Behaviors.Caching;

public class MemoryCacheInvalidationBehaviorTests
{
    [Test]
    public async Task Handle_AfterNext_InvalidatesAllKeys()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(99, new HashSet<CacheKey> { "key1", "key2" });

        await CacheAsync(memoryCache, "key1");
        await CacheAsync(memoryCache, "key2");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(99));
        Assert.That(await IsCachedAsync(memoryCache, "key1"), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, "key2"), Is.False);
    }

    [Test]
    public async Task Handle_WhenKeysNull_DoesNotThrowAndReturnsResponse()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(3, null);

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(3));
    }

    [Test]
    public async Task Handle_WhenKeysEmpty_ReturnsResponseWithoutRemovingAnything()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(0, new HashSet<CacheKey>());

        await CacheAsync(memoryCache, "other");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(0));
        Assert.That(await IsCachedAsync(memoryCache, "other"), Is.True);
    }

    [Test]
    public async Task Handle_WhenDependencyGraphConfigured_InvalidatesExpandedKeys()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var graph = CacheDependencyGraph.Create(t => t.When("order", u => u.InvalidatesGlobal("order-list")
                                                                           .InvalidatesFromParameter("customer-summary", "customer")));
        var behavior = CreateBehavior(memoryCache, graph);
        var seed = CacheKeyFactory.Create("order", 42, ("customer", 7));
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { seed });

        await CacheAsync(memoryCache, seed);
        await CacheAsync(memoryCache, "order-list");
        await CacheAsync(memoryCache, "customer-summary:7");
        await CacheAsync(memoryCache, "customer-summary:8");
        await CacheAsync(memoryCache, "untouched");

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(memoryCache, seed), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, "order-list"), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, "customer-summary:7"), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, "customer-summary:8"), Is.True);
        Assert.That(await IsCachedAsync(memoryCache, "untouched"), Is.True);
    }

    [Test]
    public async Task Handle_WhenResourceKeyInvalidated_InvalidatesEveryKeyForResource()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("customer-list") });
        var page2 = CacheKeyFactory.Create("customer-list", "search", ("page", 2), ("term", "smith"));
        var page3 = CacheKeyFactory.Create("customer-list", "search", ("page", 3), ("term", "smith"));
        var other = CacheKeyFactory.Create("order-list", "search", ("page", 2));

        await CacheAsync(memoryCache, page2);
        await CacheAsync(memoryCache, page3);
        await CacheAsync(memoryCache, other);

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(memoryCache, page2), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, page3), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, other), Is.True);
    }

    [Test]
    public async Task Handle_WhenIdentifierKeyInvalidated_LeavesOtherIdentifiersCached()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("order", 42) });

        await CacheAsync(memoryCache, CacheKeyFactory.Create("order", 42));
        await CacheAsync(memoryCache, CacheKeyFactory.Create("order", 43));

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(memoryCache, CacheKeyFactory.Create("order", 42)), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, CacheKeyFactory.Create("order", 43)), Is.True);
    }

    [Test]
    public async Task Handle_WhenKeyIsNotStructured_RemovesKey()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "discount:50%" });

        await CacheAsync(memoryCache, "discount:50%");

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(memoryCache, "discount:50%"), Is.False);
    }

    [Test]
    public async Task Handle_WhenDependencyExpansionThrows_ReturnsResponseAndInvalidatesSeeds()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var graph = new Mock<ICacheDependencyGraph>();
        var behavior = CreateBehavior(memoryCache, graph.Object);
        var response = new InvalidationPingResponse(5, new HashSet<CacheKey> { "order:42" });

        graph.Setup(t => t.GetExpandedCacheKeys(It.IsAny<IEnumerable<CacheKey>>())).Throws(new InvalidOperationException());

        await CacheAsync(memoryCache, "order:42");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(await IsCachedAsync(memoryCache, "order:42"), Is.False);
    }

    [Test]
    public async Task Handle_WhenSomeDependencyFactoriesThrow_InvalidatesKeysFromTheOthers()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var graph = CacheDependencyGraph.Create(t => t.When("order", u => u.Invalidates(new Func<CacheKeyContext, CacheKey?>(v => throw new InvalidOperationException()))
                                                                           .InvalidatesGlobal("order-list")));
        var behavior = CreateBehavior(memoryCache, graph);
        var response = new InvalidationPingResponse(5, new HashSet<CacheKey> { "order:42" });

        await CacheAsync(memoryCache, "order:42");
        await CacheAsync(memoryCache, "order-list");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(await IsCachedAsync(memoryCache, "order:42"), Is.False);
        Assert.That(await IsCachedAsync(memoryCache, "order-list"), Is.False);
    }

    [Test]
    public async Task Handle_WhenResourceKeyInvalidated_EvictsEntriesForResource()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("customer-list") });

        await CacheAsync(memoryCache, CacheKeyFactory.Create("customer-list"));
        await CacheAsync(memoryCache, CacheKeyFactory.Create("customer-list", "search", ("page", 2)));
        await CacheAsync(memoryCache, CacheKeyFactory.Create("customer-list", "search", ("page", 3)));

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(() => memoryCache.Count, Is.EqualTo(0).After(5).Seconds.PollEvery(10).MilliSeconds);
    }

    [Test]
    public async Task Handle_WhenEntryIsStoredUnderPlainKey_RemovesIt()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(memoryCache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "order:42", "order-list", "discount:50%" });

        memoryCache.Set("order:42", 1);
        memoryCache.Set("order-list", 2);
        memoryCache.Set("discount:50%", 3);

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(memoryCache.TryGetValue("order:42", out _), Is.False);
        Assert.That(memoryCache.TryGetValue("order-list", out _), Is.False);
        Assert.That(memoryCache.TryGetValue("discount:50%", out _), Is.False);
    }

    [Test]
    public async Task Handle_WhenCacheKeysThrows_ReturnsResponse()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var behavior = new MemoryCacheInvalidationBehavior<InvalidationPingRequest, ThrowingKeysResponse>(memoryCache, CacheDependencyGraph.Empty, new Mock<ILogger<MemoryCacheInvalidationBehavior<InvalidationPingRequest, ThrowingKeysResponse>>>().Object);
        var response = new ThrowingKeysResponse();

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<ThrowingKeysResponse>(response), CancellationToken.None);

        Assert.That(result, Is.SameAs(response));
    }

    [TestCase("order:42", "order:42;customer=7")]
    [TestCase("order:42;customer=7", "order:42")]
    [TestCase("order:42;customer=7", "order:42;customer=8")]
    [TestCase("order:42;customer=7", "order:42;customer=7")]
    public async Task Handle_WhenIdentifierKeyInvalidated_InvalidatesEveryKeyForIdentifier(String seed, String key)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { seed });

        await CacheAsync(cache, key);
        await CacheAsync(cache, "order:43;customer=7");
        await CacheAsync(cache, "order-list:42;customer=7");

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(cache, key), Is.False);
        Assert.That(await IsCachedAsync(cache, key), Is.True);
        Assert.That(await IsCachedAsync(cache, "order:43;customer=7"), Is.True);
        Assert.That(await IsCachedAsync(cache, "order-list:42;customer=7"), Is.True);
    }

    [Test]
    public async Task Handle_WhenRequestIsCanceledAfterNext_InvalidatesAllKeys()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "key1", "key2" });
        using var source = new CancellationTokenSource();

        await CacheAsync(cache, "key1");
        await CacheAsync(cache, "key2");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => Next(), source.Token);

        Assert.That(result, Is.SameAs(response));
        Assert.That(await IsCachedAsync(cache, "key1"), Is.False);
        Assert.That(await IsCachedAsync(cache, "key2"), Is.False);

        ValueTask<InvalidationPingResponse> Next()
        {
            source.Cancel();

            return new ValueTask<InvalidationPingResponse>(response);
        }
    }

    private static async Task CacheAsync(IMemoryCache cache, CacheKey key)
    {
        var behavior = CreateCachingBehavior(cache);

        await behavior.Handle(new CacheableRequest { CacheKey = key }, (t, u) => new ValueTask<Int32>(1), CancellationToken.None);
    }

    private static MemoryCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse> CreateBehavior(IMemoryCache cache, ICacheDependencyGraph graph)
    {
        var logger = new Mock<ILogger<MemoryCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse>>>();

        return new MemoryCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse>(cache, graph, logger.Object);
    }

    private static MemoryCachingBehavior<CacheableRequest, Int32> CreateCachingBehavior(IMemoryCache cache)
    {
        var logger = new Mock<ILogger<MemoryCachingBehavior<CacheableRequest, Int32>>>();

        return new MemoryCachingBehavior<CacheableRequest, Int32>(cache, Options.Create(new MemoryCachingBehaviorOptions()), logger.Object);
    }

    private static async Task<Boolean> IsCachedAsync(IMemoryCache cache, CacheKey key)
    {
        var behavior = CreateCachingBehavior(cache);
        var next = false;

        await behavior.Handle(new CacheableRequest { CacheKey = key }, (t, u) => Next(), CancellationToken.None);

        return ! next;

        ValueTask<Int32> Next()
        {
            next = true;

            return new ValueTask<Int32>(2);
        }
    }

    public sealed class CacheableRequest : IRequest<Int32>, IHasCacheKey
    {
        public required CacheKey CacheKey { get; init; }
    }

    public sealed class InvalidationPingRequest : IRequest<InvalidationPingResponse>;

    public sealed record InvalidationPingResponse(Int32 Value, IReadOnlySet<CacheKey>? CacheKeys) : IHasCacheInvalidationKeys
    {
        IReadOnlySet<CacheKey> IHasCacheInvalidationKeys.CacheKeys => CacheKeys ?? new HashSet<CacheKey>();
    }

    public sealed class ThrowingKeysResponse : IHasCacheInvalidationKeys
    {
        public IReadOnlySet<CacheKey> CacheKeys => throw new InvalidOperationException();
    }
}
