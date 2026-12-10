using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.MongoDb.Filtering.Extensions;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests.Filtering.Extensions;

public class FilterCriteriaExtensionTests
{
    [Test]
    public void FilterCriteria_Equal_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query, Is.Not.Null);
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : 123 }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_GreaterThan_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.GreaterThan, 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$gt\" : 123 } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_GreaterThanOrEqual_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.GreaterThanOrEqual, 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$gte\" : 123 } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_LessThan_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.LessThan, 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$lt\" : 123 } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_LessThanOrEqual_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.LessThanOrEqual, 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$lte\" : 123 } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_NotEqual_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.NotEqual, 123) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$ne\" : 123 } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_In_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.In, new[] { 123, 456 }) };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.Multiple(() =>
        {
            if (query is not null)
            {
                Assert.That(query.ElementCount, Is.EqualTo(1));
                Assert.That(query.Elements.First().Name, Is.EqualTo("_id"));
                Assert.That(query.ToString(), Is.EqualTo("{ \"_id\" : { \"$in\" : [123, 456] } }"));
            }
            else
            {
                throw new NullReferenceException();
            }
        });
    }

    [Test]
    public void FilterCriteria_In_WithInvalidParameter_IsNotValid()
    {
        var criteria = new[] { new FilterCriteria("Id", FilterOperation.In, 123) };

        Assert.Throws<ArgumentException>(() => criteria.ToFilterDefinition<SurLaTableRecord>());
    }

    [Test]
    public void ToFilterDefinition_WithNullCriteria_ReturnsEmptyFilter()
    {
        IEnumerable<FilterCriteria>? criteria = null;

        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        Assert.That(query?.ElementCount, Is.EqualTo(0));
    }

    [Test]
    public void ToFilterDefinition_WithMultipleCriteria_CombinesFilters()
    {
        var criteria = new[] { new FilterCriteria("Id", 1), new FilterCriteria("Name", "ABC") };
        var definition = criteria.ToFilterDefinition<SurLaTableRecord>();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<SurLaTableRecord>();
        var arguments = new RenderArgs<SurLaTableRecord>(serializer, registry);
        var query = definition?.Render(arguments);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(query, Is.Not.Null);
            Assert.That(query?.ElementCount, Is.EqualTo(2));
            Assert.That(query?.ToString(), Does.Contain("_id"));
            Assert.That(query?.ToString(), Does.Contain("Name"));
        }
    }

    [Test]
    public void ToFilterDefinition_WithEmptyCollection_ReturnsEmptyFilter()
    {
        Assert.That(Render([]).ElementCount, Is.Zero);
    }

    [TestCase("Identifier", "_id")]
    [TestCase("Lines.Sku", "Lines.sku")]
    [TestCase("Lines.0.Sku", "Lines.0.sku")]
    [TestCase("Lines.sku", "Lines.sku")]
    [TestCase("Labels.Color", "Labels.Color")]
    [TestCase("Anything.Nested", "Anything.Nested")]
    [TestCase("Raw.Nested", "Raw.Nested")]
    [TestCase("Notes", "notes")]
    [TestCase("notes", "notes")]
    [TestCase("Breed", "breed")]
    [TestCase("_t", "_t")]
    public void ToFilterDefinition_WithKnownField_RendersElementName(String name, String expected)
    {
        var query = RenderAs<OrderDocument>([new FilterCriteria(name, "ABC")]);

        Assert.That(query.Elements.Single().Name, Is.EqualTo(expected));
    }

    [TestCase("Customer")]
    [TestCase("name")]
    [TestCase("Lines.Missing")]
    [TestCase("")]
    public void ToFilterDefinition_WithUnknownField_ThrowsArgumentException(String name)
    {
        var criteria = new[] { new FilterCriteria(name, "ABC") };

        Assert.Throws<ArgumentException>(() => criteria.ToFilterDefinition<OrderDocument>());
    }

    [Test]
    public void ToFilterDefinition_WithMomentField_ComparesInstants()
    {
        var utc = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var moments = new Object[] { utc, DateTime.SpecifyKind(utc, DateTimeKind.Unspecified), utc.ToLocalTime(), new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(2)) };

        using (Assert.EnterMultipleScope())
        {
            foreach (var moment in moments)
            {
                Assert.That(RenderAs<OrderDocument>([new FilterCriteria("Moment", moment)])["Moment.DateTime"].ToUniversalTime(), Is.EqualTo(utc));
                Assert.That(RenderAs<OrderDocument>([new FilterCriteria("ShippedAt", FilterOperation.GreaterThan, moment)])["ShippedAt.DateTime"]["$gt"].ToUniversalTime(), Is.EqualTo(utc));
                Assert.That(RenderAs<OrderDocument>([new FilterCriteria("ShippedAt", FilterOperation.In, new[] { moment, null })])["ShippedAt.DateTime"]["$in"][0].ToUniversalTime(), Is.EqualTo(utc));
            }

            Assert.That(RenderAs<OrderDocument>([new FilterCriteria("Text", utc)])["Text"].BsonType, Is.EqualTo(BsonType.String));
            Assert.That(RenderAs<OrderDocument>([new FilterCriteria("Stamp", moments[3])])["Stamp"].ToUniversalTime(), Is.EqualTo(utc));
            Assert.That(RenderAs<OrderDocument>([new FilterCriteria("ShippedAt", null)]).ToString(), Is.EqualTo("{ \"ShippedAt.DateTime\" : null }"));
        }
    }

    [Test]
    public void FilterCriteria_Contains_RendersCaseInsensitiveRegex()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Contains, "abc") };
        var query = Render(criteria);
        var expression = query["Name"].AsBsonRegularExpression;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(query.ElementCount, Is.EqualTo(1));
            Assert.That(expression.Pattern, Is.EqualTo("abc"));
            Assert.That(expression.Options, Is.EqualTo("i"));
        }
    }

    [Test]
    public void FilterCriteria_Contains_EscapesRegexMetacharacters()
    {
        var text = @"a.b*c+d?(e)[f]{g}^h$i|j\k#l m";
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Contains, text) };
        var pattern = Render(criteria)["Name"].AsBsonRegularExpression.Pattern;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pattern, Is.EqualTo(@"a\.b\*c\+d\?\(e\)\[f]\{g}\^h\$i\|j\\k\#l\ m"));
            Assert.That(Regex.IsMatch($"before {text.ToUpperInvariant()} after", pattern, RegexOptions.IgnoreCase), Is.True);
            Assert.That(Regex.IsMatch("aXbbbccd(e)f{g}^h$i|j\\k#l m", pattern, RegexOptions.IgnoreCase), Is.False);
        }
    }

    [Test]
    public void FilterCriteria_Contains_WithNullCharacter_SerializesToBson()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Contains, "a\0b") };
        var query = Render(criteria);
        var pattern = query["Name"].AsBsonRegularExpression.Pattern;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pattern, Is.EqualTo(@"a\x00b"));
            Assert.That(Regex.IsMatch("xA\0By", pattern, RegexOptions.IgnoreCase), Is.True);
            Assert.That(() => query.ToBson(), Throws.Nothing);
        }
    }

    [Test]
    [SetCulture("de-DE")]
    public void FilterCriteria_Contains_WithNonStringValue_UsesInvariantCulture()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Contains, 1.5m) };
        var pattern = Render(criteria)["Name"].AsBsonRegularExpression.Pattern;

        Assert.That(pattern, Is.EqualTo(@"1\.5"));
    }

    [Test]
    public void FilterCriteria_Contains_WithNullValue_IsNotValid()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Contains, null) };

        Assert.Throws<ArgumentException>(() => criteria.ToFilterDefinition<SurLaTableRecord>());
    }

    [Test]
    public void FilterCriteria_In_WithByteArrayValue_IsNotValid()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.In, new Byte[] { 1, 2 }) };

        Assert.Throws<ArgumentException>(() => criteria.ToFilterDefinition<SurLaTableRecord>());
    }

    [Test]
    public void FilterCriteria_In_WithNullMember_RendersNull()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.In, new[] { "ABC", null }) };
        var query = Render(criteria);

        Assert.That(query.ToString(), Is.EqualTo("{ \"Name\" : { \"$in\" : [\"ABC\", null] } }"));
    }

    [Test]
    public void FilterCriteria_In_WithStringValue_IsNotValid()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.In, "ABC") };

        Assert.Throws<ArgumentException>(() => criteria.ToFilterDefinition<SurLaTableRecord>());
    }

    [Test]
    public void FilterCriteria_In_WithStringCollection_IsValid()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.In, new List<String> { "ABC", "DEF" }) };
        var query = Render(criteria);

        Assert.That(query.ToString(), Is.EqualTo("{ \"Name\" : { \"$in\" : [\"ABC\", \"DEF\"] } }"));
    }

    [Test]
    public void FilterCriteria_UnknownOperation_IsNotValid()
    {
        var criteria = new[] { new FilterCriteria("Name", FilterOperation.Unknown, "ABC") };

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => criteria.ToFilterDefinition<SurLaTableRecord>());

        Assert.That(exception?.ParamName, Is.EqualTo("parameters"));
    }

    private static BsonDocument Render(IEnumerable<FilterCriteria> criteria)
    {
        return RenderAs<SurLaTableRecord>(criteria);
    }

    private static BsonDocument RenderAs<TDocument>(IEnumerable<FilterCriteria> criteria)
    {
        var definition = criteria.ToFilterDefinition<TDocument>() ?? throw new InvalidOperationException();
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<TDocument>();

        return definition.Render(new RenderArgs<TDocument>(serializer, registry));
    }

    public class OrderLine
    {
        [BsonElement("sku")] public String? Sku { get; set; }
    }

    [BsonKnownTypes(typeof(PetOrderDocument))]
    public class OrderDocument
    {
        public Object? Anything { get; set; }

        public String? Id { get; set; }

        public Dictionary<String, String>? Labels { get; set; }

        public List<OrderLine>? Lines { get; set; }

        public DateTimeOffset Moment { get; set; }

        [BsonElement("notes")] public String? Notes { get; set; }

        public BsonDocument? Raw { get; set; }

        public DateTimeOffset? ShippedAt { get; set; }

        public DateTime Stamp { get; set; }

        [BsonRepresentation(BsonType.String)] public DateTimeOffset Text { get; set; }
    }

    public class PetOrderDocument : OrderDocument
    {
        [BsonElement("breed")] public String? Breed { get; set; }
    }

    public class SurLaTableRecord
    {
        [BsonId] public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
