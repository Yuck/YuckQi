using System.Text;
using Mediator;
using Microsoft.Extensions.Caching.Distributed;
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

public class DistributedCacheInvalidationBehaviorTests
{
    [Test]
    public async Task Handle_AfterNext_InvalidatesAllKeys()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(99, new HashSet<CacheKey> { "key1", "key2" });

        await CacheAsync(cache, "key1");
        await CacheAsync(cache, "key2");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(99));
        Assert.That(await IsCachedAsync(cache, "key1"), Is.False);
        Assert.That(await IsCachedAsync(cache, "key2"), Is.False);
    }

    [Test]
    public async Task Handle_WhenKeysNull_DoesNotThrowAndReturnsResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior(cache.Object, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(3, null);

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(3));

        cache.Verify(t => t.RemoveAsync(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenKeysEmpty_ReturnsResponseWithoutRemovingAnything()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior(cache.Object, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(0, new HashSet<CacheKey>());

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(0));

        cache.Verify(t => t.RemoveAsync(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenDependencyGraphConfigured_InvalidatesExpandedKeys()
    {
        var cache = CreateCache();
        var graph = CacheDependencyGraph.Create(t => t.When("order", u => u.InvalidatesGlobal("order-list")
                                                                           .InvalidatesFromParameter("customer-summary", "customer")));
        var behavior = CreateBehavior(cache, graph);
        var seed = CacheKeyFactory.Create("order", 42, ("customer", 7));
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { seed });

        await CacheAsync(cache, seed);
        await CacheAsync(cache, "order-list");
        await CacheAsync(cache, "customer-summary:7");
        await CacheAsync(cache, "customer-summary:8");
        await CacheAsync(cache, "untouched");

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(cache, seed), Is.False);
        Assert.That(await IsCachedAsync(cache, "order-list"), Is.False);
        Assert.That(await IsCachedAsync(cache, "customer-summary:7"), Is.False);
        Assert.That(await IsCachedAsync(cache, "customer-summary:8"), Is.True);
        Assert.That(await IsCachedAsync(cache, "untouched"), Is.True);
    }

    [Test]
    public async Task Handle_WhenResourceKeyInvalidated_InvalidatesEveryKeyForResource()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("customer-list") });
        var page2 = CacheKeyFactory.Create("customer-list", "search", ("page", 2), ("term", "smith"));
        var page3 = CacheKeyFactory.Create("customer-list", "search", ("page", 3), ("term", "smith"));
        var other = CacheKeyFactory.Create("order-list", "search", ("page", 2));

        await CacheAsync(cache, page2);
        await CacheAsync(cache, page3);
        await CacheAsync(cache, other);

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(cache, page2), Is.False);
        Assert.That(await IsCachedAsync(cache, page3), Is.False);
        Assert.That(await IsCachedAsync(cache, other), Is.True);
    }

    [Test]
    public async Task Handle_WhenIdentifierKeyInvalidated_LeavesOtherIdentifiersCached()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("order", 42) });

        await CacheAsync(cache, CacheKeyFactory.Create("order", 42));
        await CacheAsync(cache, CacheKeyFactory.Create("order", 43));

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(cache, CacheKeyFactory.Create("order", 42)), Is.False);
        Assert.That(await IsCachedAsync(cache, CacheKeyFactory.Create("order", 43)), Is.True);
    }

    [Test]
    public async Task Handle_WhenKeyIsNotStructured_RemovesKey()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "discount:50%" });

        await CacheAsync(cache, "discount:50%");

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await IsCachedAsync(cache, "discount:50%"), Is.False);
    }

    [Test]
    public async Task Handle_WhenDependencyExpansionThrows_ReturnsResponseAndInvalidatesSeeds()
    {
        var cache = CreateCache();
        var graph = new Mock<ICacheDependencyGraph>();
        var behavior = CreateBehavior(cache, graph.Object);
        var response = new InvalidationPingResponse(5, new HashSet<CacheKey> { "order:42" });

        graph.Setup(t => t.GetExpandedCacheKeys(It.IsAny<IEnumerable<CacheKey>>())).Throws(new InvalidOperationException());

        await CacheAsync(cache, "order:42");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(await IsCachedAsync(cache, "order:42"), Is.False);
    }

    [Test]
    public async Task Handle_WhenSomeDependencyFactoriesThrow_InvalidatesKeysFromTheOthers()
    {
        var cache = CreateCache();
        var graph = CacheDependencyGraph.Create(t => t.When("order", u => u.Invalidates(new Func<CacheKeyContext, CacheKey?>(v => throw new InvalidOperationException()))
                                                                           .InvalidatesGlobal("order-list")));
        var behavior = CreateBehavior(cache, graph);
        var response = new InvalidationPingResponse(5, new HashSet<CacheKey> { "order:42" });

        await CacheAsync(cache, "order:42");
        await CacheAsync(cache, "order-list");

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(await IsCachedAsync(cache, "order:42"), Is.False);
        Assert.That(await IsCachedAsync(cache, "order-list"), Is.False);
    }

    [Test]
    public async Task Handle_WhenResourceKeyInvalidated_RemovesResourceEntryAndGeneration()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { CacheKeyFactory.Create("customer-list") });

        await CacheAsync(cache, CacheKeyFactory.Create("customer-list"));

        var token = Encoding.UTF8.GetString(await cache.GetAsync("#g:customer-list") ?? []);

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await cache.GetAsync($"customer-list#{token}"), Is.Null);
        Assert.That(await cache.GetAsync("#g:customer-list"), Is.Null);
    }

    [Test]
    public async Task Handle_WhenEntryIsStoredUnderPlainKey_RemovesIt()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior(cache, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "order:42", "order-list", "discount:50%" });

        await cache.SetAsync("order:42", [1]);
        await cache.SetAsync("order-list", [2]);
        await cache.SetAsync("discount:50%", [3]);

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(await cache.GetAsync("order:42"), Is.Null);
        Assert.That(await cache.GetAsync("order-list"), Is.Null);
        Assert.That(await cache.GetAsync("discount:50%"), Is.Null);
    }

    [Test]
    public async Task Handle_WhenCacheKeysThrows_ReturnsResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = new DistributedCacheInvalidationBehavior<InvalidationPingRequest, ThrowingKeysResponse>(cache.Object, CacheDependencyGraph.Empty, new Mock<ILogger<DistributedCacheInvalidationBehavior<InvalidationPingRequest, ThrowingKeysResponse>>>().Object);
        var response = new ThrowingKeysResponse();

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<ThrowingKeysResponse>(response), CancellationToken.None);

        Assert.That(result, Is.SameAs(response));
    }

    [Test]
    public async Task Handle_WhenRequestIsCanceled_RemovesKeysWithAnotherToken()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior(cache.Object, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "key1", "key2" });
        using var source = new CancellationTokenSource();

        source.Cancel();

        await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), source.Token);

        cache.Verify(t => t.RemoveAsync(It.IsAny<String>(), CancellationToken.None), Times.Exactly(2));
    }

    [Test]
    public async Task Handle_WhenRemoveFails_ContinuesWithOtherKeys()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior(cache.Object, CacheDependencyGraph.Empty);
        var response = new InvalidationPingResponse(1, new HashSet<CacheKey> { "key1", "key2" });

        cache.Setup(t => t.RemoveAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());

        var result = await behavior.Handle(new InvalidationPingRequest(), (t, u) => new ValueTask<InvalidationPingResponse>(response), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(1));

        cache.Verify(t => t.RemoveAsync(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [TestCase("order:42", "order:42;customer=7")]
    [TestCase("order:42;customer=7", "order:42")]
    [TestCase("order:42;customer=7", "order:42;customer=8")]
    [TestCase("order:42;customer=7", "order:42;customer=7")]
    public async Task Handle_WhenIdentifierKeyInvalidated_InvalidatesEveryKeyForIdentifier(String seed, String key)
    {
        var cache = CreateCache();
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
        var cache = CreateCache();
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

    private static async Task CacheAsync(IDistributedCache cache, CacheKey key)
    {
        var behavior = CreateCachingBehavior(cache);

        await behavior.Handle(new CacheableRequest { CacheKey = key }, (t, u) => new ValueTask<Int32>(1), CancellationToken.None);
    }

    private static DistributedCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse> CreateBehavior(IDistributedCache cache, ICacheDependencyGraph graph)
    {
        var logger = new Mock<ILogger<DistributedCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse>>>();

        return new DistributedCacheInvalidationBehavior<InvalidationPingRequest, InvalidationPingResponse>(cache, graph, logger.Object);
    }

    private static MemoryDistributedCache CreateCache()
    {
        return new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    }

    private static DistributedCachingBehavior<CacheableRequest, Int32> CreateCachingBehavior(IDistributedCache cache)
    {
        var logger = new Mock<ILogger<DistributedCachingBehavior<CacheableRequest, Int32>>>();

        return new DistributedCachingBehavior<CacheableRequest, Int32>(cache, Options.Create(new DistributedCachingBehaviorOptions()), logger.Object);
    }

    private static async Task<Boolean> IsCachedAsync(IDistributedCache cache, CacheKey key)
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
