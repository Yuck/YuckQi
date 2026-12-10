using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using YuckQi.Application.Core.Behaviors.Caching;

namespace YuckQi.Application.Core.UnitTests.Behaviors.Caching;

public class DistributedCachingBehaviorOptionsTests
{
    [Test]
    public void Configure_WithAction_ResolvesConfiguredOptions()
    {
        var services = new ServiceCollection();

        services.Configure<DistributedCachingBehaviorOptions>(t => t.CacheDuration = TimeSpan.FromMinutes(5));

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DistributedCachingBehaviorOptions>>().Value;

        Assert.That(options.CacheDuration, Is.EqualTo(TimeSpan.FromMinutes(5)));
    }

    [Test]
    public void Configure_WithConfigurationSection_BindsOptions()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<String, String?> { ["Caching:CacheDuration"] = "00:10:00" }).Build();
        var services = new ServiceCollection();

        services.Configure<DistributedCachingBehaviorOptions>(configuration.GetSection("Caching"));

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DistributedCachingBehaviorOptions>>().Value;

        Assert.That(options.CacheDuration, Is.EqualTo(TimeSpan.FromMinutes(10)));
    }

    [Test]
    public void Defaults_HaveDurationAndNoSerializerOptions()
    {
        var options = new DistributedCachingBehaviorOptions();

        Assert.That(options.CacheDuration, Is.EqualTo(TimeSpan.FromHours(1)));
        Assert.That(options.SerializerOptions, Is.Null);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void CacheDuration_WhenNotPositive_Throws(Int32 seconds)
    {
        var duration = TimeSpan.FromSeconds(seconds);
        var options = new DistributedCachingBehaviorOptions();

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => options.CacheDuration = duration);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new DistributedCachingBehaviorOptions(duration));
            Assert.That(options.CacheDuration, Is.EqualTo(TimeSpan.FromHours(1)));
        }
    }

    [Test]
    public void CacheDuration_WhenSetToNull_IsNull()
    {
        var options = new DistributedCachingBehaviorOptions(TimeSpan.FromMinutes(1)) { CacheDuration = null };

        Assert.That(options.CacheDuration, Is.Null);
    }
}
