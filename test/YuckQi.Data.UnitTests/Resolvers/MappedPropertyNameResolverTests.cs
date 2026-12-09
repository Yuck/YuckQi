using NUnit.Framework;
using YuckQi.Data.Resolvers;

namespace YuckQi.Data.UnitTests.Resolvers;

public class MappedPropertyNameResolverTests
{
    [Test]
    public void Resolve_WhenPathIsNotMapped_UsesInnerResolver()
    {
        var resolver = new DefaultPropertyNameResolver().WithMapping<Order, OrderRecord>(t => t.Address, t => t.Location);

        Assert.That(resolver.Resolve("Name"), Is.EqualTo("Name"));
        Assert.That(resolver.Resolve("Addresses.City"), Is.EqualTo("Addresses.City"));
    }

    [Test]
    public void Resolve_WhenPrefixIsMapped_ReplacesPrefix()
    {
        var resolver = new DefaultPropertyNameResolver().WithMapping<Order, OrderRecord>(t => t.Address, t => t.Location);

        Assert.That(resolver.Resolve<Order, OrderRecord>(t => t.Address), Is.EqualTo("Location"));
        Assert.That(resolver.Resolve<Order, OrderRecord>(t => t.Address.City), Is.EqualTo("Location.City"));
        Assert.That(resolver.Resolve("Address.Country.Code"), Is.EqualTo("Location.Country.Code"));
    }

    [Test]
    public void Resolve_WhenPathAndPrefixAreMapped_UsesLongestMapping()
    {
        var cityFirst = new DefaultPropertyNameResolver().WithMapping<Order, OrderRecord>(t => t.Address.City, t => t.Town).WithMapping<Order, OrderRecord>(t => t.Address, t => t.Location);
        var cityLast = new DefaultPropertyNameResolver().WithMapping<Order, OrderRecord>(t => t.Address, t => t.Location).WithMapping<Order, OrderRecord>(t => t.Address.City, t => t.Town);

        using (Assert.EnterMultipleScope())
        {
            foreach (var resolver in new[] { cityFirst, cityLast })
            {
                Assert.That(resolver.Resolve("Address.City"), Is.EqualTo("Town"));
                Assert.That(resolver.Resolve("Address.Region"), Is.EqualTo("Location.Region"));
            }
        }
    }

    [Test]
    public void WithMapping_WhenPathIsMappedTwice_UsesLastMapping()
    {
        var resolver = new DefaultPropertyNameResolver().WithMapping<Order, OrderRecord>(t => t.Name, t => t.Town).WithMapping<Order, OrderRecord>(t => t.Name, t => t.Title);

        Assert.That(resolver.Resolve("Name"), Is.EqualTo("Title"));
    }

    [Test]
    public void WithMapping_WhenMappingsIgnoreCase_KeepsComparer()
    {
        var mappings = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase) { { "name", "Title" } };

        var resolver = new MappedPropertyNameResolver(new DefaultPropertyNameResolver(), mappings).WithMapping<Order, OrderRecord>(t => t.Address, t => t.Location);

        Assert.That(resolver.Resolve("NAME"), Is.EqualTo("Title"));
        Assert.That(mappings, Has.Count.EqualTo(1));
    }

    private sealed class Address
    {
        public String City { get; set; } = String.Empty;
    }

    private sealed class Order
    {
        public Address Address { get; set; } = new();

        public String Name { get; set; } = String.Empty;
    }

    private sealed class OrderRecord
    {
        public Address Location { get; set; } = new();

        public String Title { get; set; } = String.Empty;

        public String Town { get; set; } = String.Empty;
    }
}
