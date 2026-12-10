using System.Globalization;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Extensions;

public class DocumentQueryExtensionsTests
{
    [Test]
    public void ApplyFilter_WithContains_MatchesEscapedCaseInsensitiveRegexAndExcludesNullAndEmpty()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "a.b (c)") };

        query.Object.ApplyFilter(parameters);

        using (Assert.EnterMultipleScope())
        {
            query.Verify(t => t.WhereRegex("Name", @"(?i)a\.b\ \(c\)"), Times.Once);
            query.Verify(t => t.WhereNotEquals("Name", (Object?) null, false), Times.Once);
            query.Verify(t => t.WhereNotEquals("Name", String.Empty, false), Times.Once);
        }
    }

    [Test]
    public void ApplyFilter_WithContainsEmptyString_ExcludesOnlyNull()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, String.Empty) };

        query.Object.ApplyFilter(parameters);

        using (Assert.EnterMultipleScope())
        {
            query.Verify(t => t.WhereRegex("Name", "(?i)"), Times.Once);
            query.Verify(t => t.WhereNotEquals("Name", (Object?) null, false), Times.Once);
            query.Verify(t => t.WhereNotEquals("Name", String.Empty, false), Times.Never);
        }
    }

    [Test]
    public void ApplyFilter_WithContainsNonString_ConvertsValueToString()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Code", FilterOperation.Contains, 42) };

        query.Object.ApplyFilter(parameters);

        query.Verify(t => t.WhereRegex("Code", "(?i)42"), Times.Once);
    }

    [Test]
    public void ApplyFilter_WithContainsNonStringInAnotherCulture_ConvertsValueWithInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            var query = CreateAsyncQuery();
            var parameters = new[] { new FilterCriteria("Price", FilterOperation.Contains, 1.5m) };

            query.Object.ApplyFilter(parameters);

            query.Verify(t => t.WhereRegex("Price", @"(?i)1\.5"), Times.Once);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void ApplyFilter_WithContainsNull_ThrowsArgumentException()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, null) };

        Assert.Throws<ArgumentException>(() => query.Object.ApplyFilter(parameters));
    }

    [Test]
    public void ApplyFilter_WithContainsInTurkishCulture_LowerCasesValueWithInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var query = CreateAsyncQuery();
            var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "FILE") };

            query.Object.ApplyFilter(parameters);

            query.Verify(t => t.WhereRegex("Name", "(?i)file"), Times.Once);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void ApplyFilter_WithContainsOnSyncQuery_MatchesEscapedCaseInsensitiveRegex()
    {
        var query = new Mock<IDocumentQuery<Document>>(MockBehavior.Strict);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "X*") };

        query.Setup(t => t.WhereRegex(It.IsAny<String>(), It.IsAny<String>())).Returns(query.Object);
        query.Setup(t => t.WhereNotEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);

        query.Object.ApplyFilter(parameters);

        query.Verify(t => t.WhereRegex("Name", @"(?i)x\*"), Times.Once);
    }

    [Test]
    public void ApplyFilter_WithIn_PassesEachValue()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Code", FilterOperation.In, new[] { 1, 2 }) };

        query.Object.ApplyFilter(parameters);

        query.Verify(t => t.WhereIn("Code", It.Is<IEnumerable<Object>>(v => v.SequenceEqual(new Object[] { 1, 2 })), false), Times.Once);
    }

    [Test]
    public void ApplyFilter_WithInByteArray_ThrowsArgumentException()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Data", FilterOperation.In, new Byte[] { 1, 2 }) };

        Assert.Throws<ArgumentException>(() => query.Object.ApplyFilter(parameters));
    }

    [Test]
    public void ApplyFilter_WithInNull_ThrowsArgumentException()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, null) };

        Assert.Throws<ArgumentException>(() => query.Object.ApplyFilter(parameters));
    }

    [Test]
    public void ApplyFilter_WithInString_ThrowsArgumentException()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, "abc") };

        Assert.Throws<ArgumentException>(() => query.Object.ApplyFilter(parameters));
    }

    [Test]
    public void ApplyFilter_WithNullParameters_ReturnsQuery()
    {
        var query = CreateAsyncQuery();

        Assert.That(query.Object.ApplyFilter(null), Is.SameAs(query.Object));
    }

    [Test]
    public void ApplyFilter_WithUnknownOperation_ThrowsArgumentOutOfRangeException()
    {
        var query = CreateAsyncQuery();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Unknown, "abc") };

        Assert.Throws<ArgumentOutOfRangeException>(() => query.Object.ApplyFilter(parameters));
    }

    [TestCase("Id", 5, "id() = $p0")]
    [TestCase("Identifier", 5, "id() = $p0")]
    [TestCase("Title", "x", "ttl = $p0")]
    [TestCase("ttl", "x", "ttl = $p0")]
    [TestCase("Lines[].Sku", "x", "Lines[].Sku = $p0")]
    [TestCase("Labels.Color", "x", "Labels.Color = $p0")]
    [TestCase("Anything.Nested", "x", "Anything.Nested = $p0")]
    public void ApplyFilter_WithKnownField_QueriesStoredName(String name, Object value, String expected)
    {
        using var store = new OfflineDocumentStore("Test");
        using var session = store.OpenAsyncSession();

        var query = session.Advanced.AsyncDocumentQuery<Book>().ApplyFilter([new FilterCriteria(name, value)]);

        Assert.That(query.ToString(), Does.EndWith($"where {expected}"));
    }

    [Test]
    public void ApplyFilter_WithIdentifier_ComparesDocumentIds()
    {
        using var store = new OfflineDocumentStore("Test");
        using var session = store.OpenAsyncSession();

        var query = session.Advanced.AsyncDocumentQuery<Book>().ApplyFilter([new FilterCriteria("Identifier", 5), new FilterCriteria("Identifier", FilterOperation.In, new[] { 5, 6 })]);
        var values = query.GetIndexQuery().QueryParameters.Values;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(values.First(), Is.EqualTo("books/5"));
            Assert.That(values.Last(), Is.EqualTo(new[] { "books/5", "books/6" }));
        }
    }

    [TestCase("Missing")]
    [TestCase("Lines[].Missing")]
    [TestCase("Hidden")]
    [TestCase("")]
    public void ApplyFilter_WithUnknownField_ThrowsArgumentException(String name)
    {
        using var store = new OfflineDocumentStore("Test");
        using var session = store.OpenAsyncSession();

        var query = session.Advanced.AsyncDocumentQuery<Book>();

        Assert.Throws<ArgumentException>(() => query.ApplyFilter([new FilterCriteria(name, "x")]));
    }

    private static Mock<IAsyncDocumentQuery<Document>> CreateAsyncQuery()
    {
        var query = new Mock<IAsyncDocumentQuery<Document>>(MockBehavior.Strict);

        query.Setup(t => t.WhereIn(It.IsAny<String>(), It.IsAny<IEnumerable<Object>>(), It.IsAny<Boolean>())).Returns(query.Object);
        query.Setup(t => t.WhereNotEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);
        query.Setup(t => t.WhereRegex(It.IsAny<String>(), It.IsAny<String>())).Returns(query.Object);

        return query;
    }

    public class Book
    {
        public Object? Anything { get; set; }

        [JsonIgnore] public String? Hidden { get; set; }

        public String? Id { get; set; }

        public Dictionary<String, String>? Labels { get; set; }

        public List<BookLine>? Lines { get; set; }

        [JsonProperty("ttl")] public String? Title { get; set; }
    }

    public class BookLine
    {
        public String? Sku { get; set; }
    }

    public class Document
    {
        public Int32 Code { get; set; }

        public String? Name { get; set; }

        public Decimal Price { get; set; }
    }
}
