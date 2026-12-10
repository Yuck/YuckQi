using Moq;
using NUnit.Framework;
using Raven.Client.Documents;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.ValueObjects;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Handlers.Read;

public class SearchHandlerTests
{
    [Test]
    public async Task SearchAsync_AppliesFilterSortAndPage()
    {
        using var source = new CancellationTokenSource();
        var query = CreateQuery<Gadget>(11);
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "ad") };
        var sort = new[] { new SortCriteria("Name", SortOrder.Descending) };
        var gadget = new Gadget { Identifier = "gadgets/1-A", Name = "Gadget" };

        query.Setup(t => t.ToListAsync(source.Token)).ReturnsAsync([gadget]);

        var result = await handler.Search(parameters, new Page(2, 5), sort, session.Object, source.Token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items, Is.EqualTo(new[] { gadget }));
            Assert.That(result.TotalCount, Is.EqualTo(11));
            query.Verify(t => t.ToListAsync(source.Token), Times.Once);
            query.Verify(t => t.WhereRegex("Name", "(?i)ad"), Times.Once);
            query.Verify(t => t.OrderByDescending("Name", OrderingType.String), Times.Once);
            query.Verify(t => t.OrderBy("id()", OrderingType.String), Times.Once);
            query.Verify(t => t.Skip(5), Times.Once);
            query.Verify(t => t.Take(5), Times.Once);
            query.Verify(t => t.WaitForNonStaleResults(It.IsAny<TimeSpan?>()), Times.Never);
        }
    }

    [Test]
    public async Task SearchAsync_WhenCollectionAttributeIsApplied_Searches()
    {
        var query = CreateQuery<Widget>();
        var session = CreateSession(query.Object, new DocumentConventions().UseCollectionAttributes());
        var handler = new SearchHandler<Widget, String, IAsyncDocumentSession>();

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var result = await handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], session.Object, CancellationToken.None);

        Assert.That(result.TotalCount, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_WhenCollectionAttributeIsNotApplied_ThrowsInvalidOperationException()
    {
        var query = CreateQuery<Widget>();
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Widget, String, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], session.Object, CancellationToken.None));
    }

    [Test]
    public async Task SearchAsync_WhenWaitingForNonStaleResults_WaitsOnce()
    {
        var query = CreateQuery<Gadget>();
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession>(new QueryOptions(true));

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], session.Object, CancellationToken.None);

        query.Verify(t => t.WaitForNonStaleResults(null), Times.Once);
    }

    [Test]
    public void Search_ReturnsItemsAndTotalFromOneQuery()
    {
        var query = CreateQuery<Gadget>(11);
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession>();
        var gadget = new Gadget { Identifier = "gadgets/1-A", Name = "Gadget" };

        query.Setup(t => t.ToListAsync(CancellationToken.None)).ReturnsAsync([gadget]);

        var result = handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], session.Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items, Is.EqualTo(new[] { gadget }));
            Assert.That(result.TotalCount, Is.EqualTo(11));
            query.Verify(t => t.ToListAsync(CancellationToken.None), Times.Once);
        }
    }

    [Test]
    public async Task SearchAsync_WhenTotalExceedsInt32_ThrowsInvalidOperationException()
    {
        var query = CreateQuery<Gadget>(Int32.MaxValue + 1L);
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession>();

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], session.Object, CancellationToken.None));
    }

    [TestCase("Price", OrderingType.Double)]
    [TestCase("Quantity", OrderingType.Long)]
    [TestCase("Rank", OrderingType.Long)]
    [TestCase("Grade", OrderingType.String)]
    [TestCase("Parts.Count", OrderingType.Long)]
    [TestCase("Parts[].Weight", OrderingType.Double)]
    public async Task SearchAsync_SortsByFieldTypeAndThenById(String field, OrderingType expected)
    {
        var query = CreateQuery<Gizmo>();
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession, Gizmo>(CreateMapper().Object);

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [new SortCriteria(field, SortOrder.Ascending)], session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            query.Verify(t => t.OrderBy(field, expected), Times.Once);
            query.Verify(t => t.OrderBy("id()", OrderingType.String), Times.Once);
        }
    }

    [TestCase("Id")]
    [TestCase("Identifier")]
    public async Task SearchAsync_WhenSortedById_OrdersByItOnce(String field)
    {
        var query = CreateQuery<Gizmo>();
        var session = CreateSession(query.Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession, Gizmo>(CreateMapper().Object);

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [new SortCriteria(field, SortOrder.Descending)], session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            query.Verify(t => t.OrderByDescending("id()", OrderingType.String), Times.Once);
            query.Verify(t => t.OrderBy(It.IsAny<String>(), It.IsAny<OrderingType>()), Times.Never);
        }
    }

    [Test]
    public async Task SearchAsync_WithUnknownSortName_ThrowsArgumentException()
    {
        var session = CreateSession(CreateQuery<Gadget>().Object, new DocumentConventions());
        var handler = new SearchHandler<Gadget, String, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [new SortCriteria("Missing", SortOrder.Ascending)], session.Object, CancellationToken.None));
    }

    private static Mock<IMapper> CreateMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<IReadOnlyCollection<Gadget>>(It.IsAny<Object>())).Returns([]);

        return mapper;
    }

    private static Mock<IAsyncDocumentQuery<TDocument>> CreateQuery<TDocument>(Int64 total = 0)
    {
        var query = new Mock<IAsyncDocumentQuery<TDocument>>(MockBehavior.Strict);
        var statistics = new QueryStatistics { TotalResults = total };

        query.Setup(t => t.OrderBy(It.IsAny<String>(), It.IsAny<OrderingType>())).Returns(query.Object);
        query.Setup(t => t.OrderByDescending(It.IsAny<String>(), It.IsAny<OrderingType>())).Returns(query.Object);
        query.Setup(t => t.Skip(It.IsAny<Int64>())).Returns(query.Object);
        query.Setup(t => t.Statistics(out statistics)).Returns(query.Object);
        query.Setup(t => t.Take(It.IsAny<Int64>())).Returns(query.Object);
        query.Setup(t => t.WaitForNonStaleResults(It.IsAny<TimeSpan?>())).Returns(query.Object);
        query.Setup(t => t.WhereNotEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);
        query.Setup(t => t.WhereRegex(It.IsAny<String>(), It.IsAny<String>())).Returns(query.Object);

        return query;
    }

    private static Mock<IAsyncDocumentSession> CreateSession<TDocument>(IAsyncDocumentQuery<TDocument> query, DocumentConventions conventions)
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var session = new Mock<IAsyncDocumentSession>();
        var store = new Mock<IDocumentStore>();

        store.Setup(t => t.Conventions).Returns(conventions);
        advanced.Setup(t => t.AsyncDocumentQuery<TDocument>(It.IsAny<String>(), It.IsAny<String>(), It.IsAny<Boolean>())).Returns(query);
        advanced.Setup(t => t.DocumentStore).Returns(store.Object);
        session.Setup(t => t.Advanced).Returns(advanced.Object);

        return session;
    }

    public record Gadget : DomainEntityBase<String>
    {
        public String? Name { get; set; }
    }

    [Collection("Contraptions")]
    public record Widget : DomainEntityBase<String>;

    public enum Grade
    {
        Plain,
        Premium
    }

    public class Gizmo
    {
        public Grade Grade { get; set; }

        public String? Id { get; set; }

        public List<GizmoPart>? Parts { get; set; }

        public Decimal Price { get; set; }

        public Int32 Quantity { get; set; }

        public Int64? Rank { get; set; }
    }

    public class GizmoPart
    {
        public Double Weight { get; set; }
    }
}
