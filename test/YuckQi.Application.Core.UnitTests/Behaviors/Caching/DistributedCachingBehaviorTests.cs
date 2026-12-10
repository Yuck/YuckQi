using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Mediator;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Application.Core.Behaviors.Caching;
using YuckQi.Application.Core.Behaviors.Validation;
using YuckQi.Domain.Validation;

namespace YuckQi.Application.Core.UnitTests.Behaviors.Caching;

public class DistributedCachingBehaviorTests
{
    [Test]
    public async Task Handle_WhenCacheHit_ReturnsCachedResponseAndDoesNotCallNext()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<Int32>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        var calls = 0;

        await behavior.Handle(request, (t, u) => Next(), CancellationToken.None);

        var result = await behavior.Handle(request, (t, u) => Next(), CancellationToken.None);

        Assert.That(result, Is.EqualTo(42));
        Assert.That(calls, Is.EqualTo(1));

        ValueTask<Int32> Next()
        {
            calls++;

            return new ValueTask<Int32>(42);
        }
    }

    [Test]
    public async Task Handle_WhenCacheKeyIsDefault_CallsNextAndDoesNotCacheResponse()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<Int32>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = default };

        var first = await behavior.Handle(request, (t, u) => new ValueTask<Int32>(1), CancellationToken.None);
        var second = await behavior.Handle(request, (t, u) => new ValueTask<Int32>(2), CancellationToken.None);

        Assert.That(first, Is.EqualTo(1));
        Assert.That(second, Is.EqualTo(2));
    }

    [Test]
    public async Task Handle_WhenCacheMiss_CallsNextAndCachesResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions(TimeSpan.FromMinutes(5)));
        var request = new CacheablePingRequest();
        var expected = 7;

        cache.Setup(t => t.GetAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ReturnsAsync((Byte[]?) null);

        var result = await behavior.Handle(request, (t, u) => new ValueTask<Int32>(expected), CancellationToken.None);

        Assert.That(result, Is.EqualTo(expected));

        cache.Verify(t => t.SetAsync("#g:ping", It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(t => t.GetAsync(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.Is<Byte[]>(u => Encoding.UTF8.GetString(u).Contains(expected.ToString(), StringComparison.Ordinal)), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handle_WhenAnotherResponseTypeIsCachedUnderKey_DoesNotReadIt()
    {
        var cache = CreateCache();
        var summaryBehavior = CreateBehavior<CustomerSummary>(cache, new DistributedCachingBehaviorOptions());
        var detailBehavior = CreateBehavior<CustomerDetail>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = "customer:42" };
        var detail = new CustomerDetail(42, "someone@example.com");
        var next = false;

        await summaryBehavior.Handle(request, (t, u) => new ValueTask<CustomerSummary>(new CustomerSummary(42, "Someone")), CancellationToken.None);

        var result = await detailBehavior.Handle(request, (t, u) => Next(), CancellationToken.None);

        Assert.That(result, Is.EqualTo(detail));
        Assert.That(next, Is.True);

        ValueTask<CustomerDetail> Next()
        {
            next = true;

            return new ValueTask<CustomerDetail>(detail);
        }
    }

    [Test]
    public async Task Handle_WhenEntryIsNotInCachedFormat_TreatsAsMiss()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<CustomerDetail>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = "customer:42" };
        var detail = new CustomerDetail(42, "someone@example.com");

        await cache.SetAsync("#g:customer", Encoding.UTF8.GetBytes("token"));
        await cache.SetAsync("customer:42#token", JsonSerializer.SerializeToUtf8Bytes(new CustomerSummary(42, "Someone")));

        var result = await behavior.Handle(request, (t, u) => new ValueTask<CustomerDetail>(detail), CancellationToken.None);

        Assert.That(result, Is.EqualTo(detail));
    }

    [Test]
    public async Task Handle_WhenResponseHasValidationErrors_DoesNotCacheResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<ValidationResponse<String>>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        var failed = new ValidationResponse<String> { ValidationResults = [new Result([new ResultDetail("Invalid.")])] };

        var result = await behavior.Handle(request, (t, u) => new ValueTask<ValidationResponse<String>>(failed), CancellationToken.None);

        Assert.That(result, Is.SameAs(failed));

        cache.Verify(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenResponseHasOnlyWarningsAndDefaultSerializerOptions_CachesResponse()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<ValidationResponse<String>>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        var warned = new ValidationResponse<String> { Value = "value", ValidationResults = [new Result([new ResultDetail("Careful.", "careful", "Name", ResultType.Warning)])] };

        await behavior.Handle(request, (t, u) => new ValueTask<ValidationResponse<String>>(warned), CancellationToken.None);

        var result = await behavior.Handle(request, (t, u) => throw new InvalidOperationException(), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo("value"));
        Assert.That(result.ValidationResults, Is.EqualTo(warned.ValidationResults));
    }

    [Test]
    public async Task Handle_WhenResponseLosesStateInRoundTrip_DoesNotCacheResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<PrivateSetterResponse>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        var response = PrivateSetterResponse.Create("original");

        var result = await behavior.Handle(request, (t, u) => new ValueTask<PrivateSetterResponse>(response), CancellationToken.None);

        Assert.That(result, Is.SameAs(response));

        cache.Verify(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenResponseIsNull_DoesNotCacheResponse()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<String?>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();

        var result = await behavior.Handle(request, (t, u) => new ValueTask<String?>(default(String)), CancellationToken.None);

        Assert.That(result, Is.Null);

        cache.Verify(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenGetIsCanceled_ThrowsAndDoesNotCallNext()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        using var source = new CancellationTokenSource();
        var next = false;

        source.Cancel();
        cache.Setup(t => t.GetAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException(source.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await behavior.Handle(request, (t, u) => Next(), source.Token));
        Assert.That(next, Is.False);

        ValueTask<Int32> Next()
        {
            next = true;

            return new ValueTask<Int32>(0);
        }
    }

    [Test]
    public async Task Handle_WhenSetIsCanceled_Throws()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();
        using var source = new CancellationTokenSource();

        cache.Setup(t => t.GetAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ReturnsAsync((Byte[]?) null);
        cache.Setup(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException(source.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await behavior.Handle(request, (t, u) => Next(), source.Token));

        ValueTask<Int32> Next()
        {
            source.Cancel();

            return new ValueTask<Int32>(7);
        }
    }

    [Test]
    public async Task Handle_WhenGetFails_CallsNext()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest();

        cache.Setup(t => t.GetAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());

        var result = await behavior.Handle(request, (t, u) => new ValueTask<Int32>(7), CancellationToken.None);

        Assert.That(result, Is.EqualTo(7));

        cache.Verify(t => t.SetAsync(It.IsAny<String>(), It.IsAny<Byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenGenerationExists_ReusesIt()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<Int32>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = "customers:list;page=2" };

        await cache.SetAsync("#g:customers", Encoding.UTF8.GetBytes("token"));
        await cache.SetAsync("#g:customers:list", Encoding.UTF8.GetBytes("other"));

        await behavior.Handle(request, (t, u) => new ValueTask<Int32>(7), CancellationToken.None);

        Assert.That(await cache.GetAsync("customers:list;page=2#token#other"), Is.Not.Null);
        Assert.That(Encoding.UTF8.GetString(await cache.GetAsync("#g:customers") ?? []), Is.EqualTo("token"));
    }

    [Test]
    public async Task Handle_WhenResourceGenerationIsRemoved_TreatsAsMiss()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<Int32>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = "customers:list;page=2" };

        await behavior.Handle(request, (t, u) => new ValueTask<Int32>(1), CancellationToken.None);
        await cache.RemoveAsync("#g:customers");

        var result = await behavior.Handle(request, (t, u) => new ValueTask<Int32>(2), CancellationToken.None);

        Assert.That(result, Is.EqualTo(2));
    }

    [Test]
    public async Task Handle_WhenKeyIsNotStructured_CachesUnderUnstructuredKey()
    {
        var cache = CreateCache();
        var behavior = CreateBehavior<Int32>(cache, new DistributedCachingBehaviorOptions());
        var request = new CacheablePingRequest { CacheKey = "discount:50%" };

        await behavior.Handle(request, (t, u) => new ValueTask<Int32>(7), CancellationToken.None);

        Assert.That(await cache.GetAsync("#r:discount:50%"), Is.Not.Null);
        Assert.That(await cache.GetAsync("discount:50%"), Is.Null);
    }

    [Test]
    public async Task Handle_WhenCacheDurationIsNotSet_StoresEntryWithExpiration()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions());

        await behavior.Handle(new CacheablePingRequest(), (t, u) => new ValueTask<Int32>(7), CancellationToken.None);

        cache.Verify(t => t.SetAsync(It.Is<String>(u => u.StartsWith("ping#", StringComparison.Ordinal)), It.IsAny<Byte[]>(), It.Is<DistributedCacheEntryOptions>(u => u.AbsoluteExpirationRelativeToNow == TimeSpan.FromHours(1)), It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(t => t.SetAsync("#g:ping", It.IsAny<Byte[]>(), It.Is<DistributedCacheEntryOptions>(u => u.AbsoluteExpirationRelativeToNow == null && u.SlidingExpiration == null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handle_WhenKeyHasParameters_StoresIdentifierGenerationWithSlidingExpiration()
    {
        var cache = new Mock<IDistributedCache>();
        var behavior = CreateBehavior<Int32>(cache.Object, new DistributedCachingBehaviorOptions(TimeSpan.FromMinutes(5)));

        await behavior.Handle(new CacheablePingRequest { CacheKey = "customers:list;page=2" }, (t, u) => new ValueTask<Int32>(7), CancellationToken.None);

        cache.Verify(t => t.SetAsync("#g:customers:list", It.IsAny<Byte[]>(), It.Is<DistributedCacheEntryOptions>(u => u.SlidingExpiration == TimeSpan.FromMinutes(5)), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handle_WhenNestedTypeGainsProperty_TreatsAsMiss()
    {
        var cache = CreateCache();
        var before = CreateBehavior<IReadOnlyList<Contact>>(cache, new DistributedCachingBehaviorOptions { SerializerOptions = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveName } } } });
        var after = CreateBehavior<IReadOnlyList<Contact>>(cache, new DistributedCachingBehaviorOptions { SerializerOptions = new JsonSerializerOptions() });
        var request = new CacheablePingRequest { CacheKey = "customer:42" };
        var calls = 0;

        await before.Handle(request, (t, u) => Next(), CancellationToken.None);
        await before.Handle(request, (t, u) => Next(), CancellationToken.None);

        var result = await after.Handle(request, (t, u) => Next(), CancellationToken.None);

        Assert.That(calls, Is.EqualTo(2));
        Assert.That(result.Single().Name, Is.EqualTo("Someone"));

        ValueTask<IReadOnlyList<Contact>> Next()
        {
            calls++;

            return new ValueTask<IReadOnlyList<Contact>>([new Contact { Id = 42, Name = "Someone" }]);
        }

        void RemoveName(JsonTypeInfo info)
        {
            foreach (var property in info.Properties.Where(t => t.Name == nameof(Contact.Name)).ToList())
                info.Properties.Remove(property);
        }
    }

    [Test]
    public async Task Handle_WhenResponseContractChanged_TreatsAsMiss()
    {
        var cache = CreateCache();
        var camelCase = new DistributedCachingBehaviorOptions { SerializerOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true } };
        var before = CreateBehavior<CustomerSummary>(cache, camelCase);
        var after = CreateBehavior<CustomerSummary>(cache, new DistributedCachingBehaviorOptions { SerializerOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true } });
        var request = new CacheablePingRequest { CacheKey = "customer:42" };

        await before.Handle(request, (t, u) => new ValueTask<CustomerSummary>(new CustomerSummary(42, "before")), CancellationToken.None);

        var result = await after.Handle(request, (t, u) => new ValueTask<CustomerSummary>(new CustomerSummary(42, "after")), CancellationToken.None);

        Assert.That(result.Name, Is.EqualTo("after"));
    }

    private static DistributedCachingBehavior<CacheablePingRequest, TResponse> CreateBehavior<TResponse>(IDistributedCache cache, DistributedCachingBehaviorOptions options)
    {
        var logger = new Mock<ILogger<DistributedCachingBehavior<CacheablePingRequest, TResponse>>>();

        return new DistributedCachingBehavior<CacheablePingRequest, TResponse>(cache, Options.Create(options), logger.Object);
    }

    private static MemoryDistributedCache CreateCache()
    {
        return new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    }

    public sealed class CacheablePingRequest : IRequest<Int32>, IHasCacheKey
    {
        public CacheKey CacheKey { get; set; } = "ping";
    }

    public sealed class Contact
    {
        public Int32 Id { get; set; }

        public String? Name { get; set; }
    }

    public sealed record CustomerDetail(Int32 Id, String Email);

    public sealed record CustomerSummary(Int32 Id, String Name);

    public sealed class PrivateSetterResponse
    {
        public String? Name { get; private set; }

        public static PrivateSetterResponse Create(String name)
        {
            return new PrivateSetterResponse { Name = name };
        }
    }
}
