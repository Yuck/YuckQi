using System.Globalization;
using NUnit.Framework;
using YuckQi.Application.Core.Behaviors.Caching;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

namespace YuckQi.Application.Core.UnitTests.Behaviors.Caching.DependencyGraph.Factories;

public class CacheKeyFactoryTests
{
    [Test]
    public void Create_WithResourceOnly_ReturnsCacheKey()
    {
        var key = CacheKeyFactory.Create("order-list");

        Assert.That((String) key, Is.EqualTo("order-list"));
    }

    [Test]
    public void Create_WithIdentifier_ReturnsCacheKey()
    {
        Assert.That((String) CacheKeyFactory.Create("order", 42), Is.EqualTo("order:42"));
    }

    [Test]
    public void Create_WithParameters_ReturnsCacheKey()
    {
        var key = CacheKeyFactory.Create("order", 42, ("customer", 7), ("region", "east"));

        Assert.That((String) key, Is.EqualTo("order:42;customer=7;region=east"));
    }

    [Test]
    public void Create_WhenIdentifierContainsSeparators_EscapesThem()
    {
        var key = CacheKeyFactory.Create("order", "A;region=eu");

        Assert.That((String) key, Is.EqualTo("order:A%3Bregion%3Deu"));

        var parts = ParseSuccessfully(key);

        Assert.That(parts.Identifier, Is.EqualTo("A;region=eu"));
        Assert.That(parts.Parameters, Is.Empty);
    }

    [Test]
    public void Create_WhenResourceContainsSeparators_EscapesThem()
    {
        var key = CacheKeyFactory.Create("tenant:a");

        Assert.That((String) key, Is.EqualTo("tenant%3Aa"));
        Assert.That(ParseSuccessfully(key).Resource, Is.EqualTo("tenant:a"));
    }

    [TestCase("a:b")]
    [TestCase("a;b")]
    [TestCase("a=b")]
    [TestCase("50%")]
    [TestCase("%3A")]
    [TestCase("tag#1")]
    [TestCase(" padded ")]
    [TestCase("ünïcødé")]
    [TestCase("a:b;c=d%e#f")]
    public void Create_ThenTryParse_RoundTripsAnyValue(String value)
    {
        var key = CacheKeyFactory.Create(value, value, (value, value), ("other", value));
        var parts = ParseSuccessfully(key);

        Assert.That(parts.Resource, Is.EqualTo(value));
        Assert.That(parts.Identifier, Is.EqualTo(value));
        Assert.That(parts.Parameters[value], Is.EqualTo(value));
        Assert.That(parts.Parameters["other"], Is.EqualTo(value));
        Assert.That(parts.ToKey(), Is.EqualTo(key));
    }

    [Test]
    public void Create_FormatsValuesWithInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        var date = new DateTime(2026, 11, 28, 13, 45, 30, DateTimeKind.Utc);

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var german = CacheKeyFactory.Create("price", 1.5m, ("at", date), ("ratio", 0.25d));

            CultureInfo.CurrentCulture = new CultureInfo("en-US");

            var american = CacheKeyFactory.Create("price", 1.5m, ("at", date), ("ratio", 0.25d));

            Assert.That((String) german, Is.EqualTo("price:1.5;at=2026-11-28T13%3A45%3A30.0000000Z;ratio=0.25"));
            Assert.That(american, Is.EqualTo(german));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void Create_SortsParametersByName()
    {
        var first = CacheKeyFactory.Create("customer-list", "search", ("size", 20), ("page", 1));
        var second = CacheKeyFactory.Create("customer-list", "search", ("page", 1), ("size", 20));

        Assert.That((String) first, Is.EqualTo("customer-list:search;page=1;size=20"));
        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Create_SortsParametersByOrdinalName()
    {
        var key = CacheKeyFactory.Create("q", 1, ("b", 1), ("a", 2), ("B", 3));

        Assert.That((String) key, Is.EqualTo("q:1;B=3;a=2;b=1"));
    }

    [Test]
    public void Create_WhenParameterNameIsRepeated_Throws()
    {
        Assert.That(() => CacheKeyFactory.Create("order", 42, ("customer", 7), ("customer", 8)), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Create_WhenIdentifierFormatsAsWhiteSpace_Throws()
    {
        Assert.That(() => CacheKeyFactory.Create("order", " "), Throws.TypeOf<ArgumentException>());
        Assert.That(() => CacheKeyFactory.Create("order", 1, ("name", " ")), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void TryParse_WithResourceOnly_Succeeds()
    {
        var parts = ParseSuccessfully("order-list");

        Assert.That(parts.Resource, Is.EqualTo("order-list"));
        Assert.That(parts.Identifier, Is.Null);
        Assert.That(parts.Parameters, Is.Empty);
        Assert.That((String) parts.ToKey(), Is.EqualTo("order-list"));
    }

    [Test]
    public void TryParse_WithIdentifier_Succeeds()
    {
        var parts = ParseSuccessfully("order:42");

        Assert.That(parts.Resource, Is.EqualTo("order"));
        Assert.That(parts.Identifier, Is.EqualTo("42"));
        Assert.That(parts.Parameters, Is.Empty);
        Assert.That((String) parts.ToKey(), Is.EqualTo("order:42"));
    }

    [Test]
    public void TryParse_WithParameters_Succeeds()
    {
        var parts = ParseSuccessfully("order:42;customer=7;region=east");

        Assert.That(parts.Resource, Is.EqualTo("order"));
        Assert.That(parts.Identifier, Is.EqualTo("42"));
        Assert.That(parts.Parameters["customer"], Is.EqualTo("7"));
        Assert.That(parts.Parameters["region"], Is.EqualTo("east"));
        Assert.That((String) parts.ToKey(), Is.EqualTo("order:42;customer=7;region=east"));
    }

    [Test]
    public void TryParse_WhenNullOrWhiteSpace_ReturnsFalse()
    {
        Assert.That(CacheKeyFactory.TryParse((String?) null, out var parts), Is.False);
        Assert.That(parts, Is.Null);
        Assert.That(CacheKeyFactory.TryParse(" ", out parts), Is.False);
        Assert.That(parts, Is.Null);
    }

    [Test]
    public void TryParse_WhenMalformed_ReturnsFalse()
    {
        Assert.That(CacheKeyFactory.TryParse(":42", out var parts), Is.False);
        Assert.That(parts, Is.Null);
        Assert.That(CacheKeyFactory.TryParse("order:", out parts), Is.False);
        Assert.That(parts, Is.Null);
        Assert.That(CacheKeyFactory.TryParse("order:42;customer", out parts), Is.False);
        Assert.That(parts, Is.Null);
        Assert.That(CacheKeyFactory.TryParse("order:42;=7", out parts), Is.False);
        Assert.That(parts, Is.Null);
    }

    [TestCase("order:50%")]
    [TestCase("order:50%2")]
    [TestCase("order:%41")]
    [TestCase("order:%zz")]
    [TestCase("order:a%3ab")]
    [TestCase("order:a%3bb")]
    [TestCase("order:a#b")]
    [TestCase("order:12:30")]
    [TestCase("order=1")]
    [TestCase("order:42;a=1=2")]
    [TestCase("order:42;")]
    [TestCase("order:42;;a=1")]
    [TestCase("order:42;a=1;a=2")]
    [TestCase("order:42;a= ")]
    [TestCase("order:%20")]
    public void TryParse_WhenNotProducedByCreate_ReturnsFalse(String key)
    {
        Assert.That(CacheKeyFactory.TryParse(key, out var parts), Is.False);
        Assert.That(parts, Is.Null);
    }

    [Test]
    public void TryParse_WhenParametersAreUnordered_Succeeds()
    {
        var parts = ParseSuccessfully("order:42;region=east;customer=7");

        Assert.That(parts.Parameters["customer"], Is.EqualTo("7"));
        Assert.That(parts.Parameters["region"], Is.EqualTo("east"));
        Assert.That((String) parts.ToKey(), Is.EqualTo("order:42;customer=7;region=east"));
    }

    [Test]
    public void CacheKey_WhenNullOrWhiteSpace_Throws()
    {
        Assert.That(() => new CacheKey(" "), Throws.TypeOf<ArgumentException>());
        Assert.That(() => (CacheKey) "", Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void CacheKey_WhenDefault_ConvertsToEmptyString()
    {
        var key = default(CacheKey);

        Assert.That((String) key, Is.Empty);
        Assert.That(key.ToString(), Is.Empty);
    }

    [Test]
    public void Create_WithSetsOrDictionariesInDifferentOrder_CreatesSameKey()
    {
        var firstSet = CacheKeyFactory.Create("batch", new HashSet<String> { "a", "b" });
        var secondSet = CacheKeyFactory.Create("batch", new HashSet<String> { "b", "a" });
        var firstMap = CacheKeyFactory.Create("batch", 1, ("map", new Dictionary<String, Int32> { ["x"] = 1, ["y"] = 2 }));
        var secondMap = CacheKeyFactory.Create("batch", 1, ("map", new Dictionary<String, Int32> { ["y"] = 2, ["x"] = 1 }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstSet, Is.EqualTo(secondSet));
            Assert.That(ParseSuccessfully(secondSet).Identifier, Is.EqualTo("[\"a\",\"b\"]"));
            Assert.That(firstMap, Is.EqualTo(secondMap));
        }
    }

    [Test]
    public void Create_WithListsInDifferentOrder_CreatesDifferentKeys()
    {
        Assert.That(CacheKeyFactory.Create("batch", new List<Int32> { 1, 2 }), Is.Not.EqualTo(CacheKeyFactory.Create("batch", new List<Int32> { 2, 1 })));
    }

    [Test]
    public void Create_WithDifferentCollections_CreatesDifferentKeys()
    {
        var first = CacheKeyFactory.Create("batch", new[] { 1, 2 });
        var second = CacheKeyFactory.Create("batch", new[] { 3, 4 });
        var list = CacheKeyFactory.Create("batch", 1, ("ids", new List<Int32> { 1, 2 }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(ParseSuccessfully(first).Identifier, Is.EqualTo("[\"1\",\"2\"]"));
            Assert.That(ParseSuccessfully(list).Parameters["ids"], Is.EqualTo("[\"1\",\"2\"]"));
        }
    }

    [Test]
    public void Create_WithElementsContainingSeparators_KeepsElementsApart()
    {
        var joined = CacheKeyFactory.Create("tags", new[] { "a\",\"b" });
        var separate = CacheKeyFactory.Create("tags", new[] { "a", "b" });

        Assert.That(joined, Is.Not.EqualTo(separate));
    }

    [Test]
    public void Create_WithNullElement_DiffersFromNullText()
    {
        Assert.That(CacheKeyFactory.Create("tags", new[] { null, "a" }), Is.Not.EqualTo(CacheKeyFactory.Create("tags", new[] { "null", "a" })));
    }

    [Test]
    public void Create_WithRecords_FormatsPropertiesWithInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var german = CacheKeyFactory.Create("report", new ReportQuery(1.5m, [1, 2]));

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var american = CacheKeyFactory.Create("report", new ReportQuery(1.5m, [1, 2]));
            var other = CacheKeyFactory.Create("report", new ReportQuery(1.5m, [3]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(german, Is.EqualTo(american));
                Assert.That(american, Is.Not.EqualTo(other));
                Assert.That(ParseSuccessfully(american).Identifier, Is.EqualTo("{Ids=\"[\\\"1\\\",\\\"2\\\"]\",Minimum=\"1.5\"}"));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void Create_WithTuplesAndAnonymousTypes_FormatsValues()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ParseSuccessfully(CacheKeyFactory.Create("pair", (1, "a"))).Identifier, Is.EqualTo("(\"1\",\"a\")"));
            Assert.That(ParseSuccessfully(CacheKeyFactory.Create("pair", new { B = 2, A = 1 })).Identifier, Is.EqualTo("{A=\"1\",B=\"2\"}"));
            Assert.That(CacheKeyFactory.Create("pair", new { A = new[] { 1 } }), Is.Not.EqualTo(CacheKeyFactory.Create("pair", new { A = new[] { 2 } })));
        }
    }

    [Test]
    public void Create_WithDictionary_FormatsEntries()
    {
        var key = CacheKeyFactory.Create("map", new Dictionary<String, Int32> { ["a"] = 1 });

        Assert.That(ParseSuccessfully(key).Identifier, Is.EqualTo("[\"{Key=\\\"a\\\",Value=\\\"1\\\"}\"]"));
    }

    [Test]
    public void Create_WithOwnToString_UsesIt()
    {
        Assert.That(ParseSuccessfully(CacheKeyFactory.Create("customer", new CustomerCode("C-1"))).Identifier, Is.EqualTo("C-1"));
    }

    [Test]
    public void Create_WithTypeWithoutValues_Throws()
    {
        Assert.That(() => CacheKeyFactory.Create("thing", new Object()), Throws.TypeOf<ArgumentException>());
        Assert.That(() => CacheKeyFactory.Create("thing", 1, ("filter", new Opaque())), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Create_WithSelfReference_Throws()
    {
        var node = new Node();

        node.Next = node;

        Assert.That(() => CacheKeyFactory.Create("node", node), Throws.TypeOf<ArgumentException>());
    }

    private static CacheKeyParts ParseSuccessfully(String key)
    {
        if (CacheKeyFactory.TryParse(key, out var parts))
            return parts;

        throw new AssertionException($"Expected '{key}' to parse as a cache key.");
    }

    private sealed class CustomerCode(String value)
    {
        public override String ToString()
        {
            return value;
        }
    }

    private sealed class Node
    {
        public Node? Next { get; set; }
    }

    private sealed class Opaque
    {
        private readonly Int32 _value = 1;

        public Int32 GetValue()
        {
            return _value;
        }
    }

    private sealed record ReportQuery(Decimal Minimum, IReadOnlyList<Int32> Ids);
}
