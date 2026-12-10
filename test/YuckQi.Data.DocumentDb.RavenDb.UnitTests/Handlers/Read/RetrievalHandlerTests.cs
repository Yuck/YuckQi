using Moq;
using NUnit.Framework;
using Raven.Client.Documents;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;
using YuckQi.Data.Filtering;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Handlers.Read;

public class RetrievalHandlerTests
{
    [Test]
    public void Get_ByFilterCriteria_WhenSeveralDocumentsMatch_ThrowsInvalidOperationException()
    {
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", "Same") };

        query.Setup(t => t.SingleOrDefaultAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());

        Assert.Throws<InvalidOperationException>(() => handler.Get(parameters, session.Object));
    }

    [Test]
    public async Task GetAsync_ByFilterCriteria_ReadsSingleMatchWithCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var document = new SurLaTableDocument { Identifier = "surlatables/1-A", Name = "ABC" };

        query.Setup(t => t.SingleOrDefaultAsync(source.Token)).ReturnsAsync(document);

        var result = await handler.Get(parameters, session.Object, source.Token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(document));
            query.Verify(t => t.WhereEquals("Name", "ABC", false), Times.Once);
            query.Verify(t => t.SingleOrDefaultAsync(source.Token), Times.Once);
        }
    }

    [Test]
    public async Task GetAsync_ByFilterCriteria_WhenSeveralDocumentsMatch_ThrowsInvalidOperationException()
    {
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", "Same") };

        query.Setup(t => t.SingleOrDefaultAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Get(parameters, session.Object, CancellationToken.None));
    }

    [Test]
    public async Task GetAsync_ById_WhenDatabaseDiffers_ThrowsInvalidOperationException()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new RetrievalHandler<InventoryDocument, String, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Get("inventorydocuments/1-A", session, CancellationToken.None));

        Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
    }

    [Test]
    public async Task GetListAsync_ByFilterCriteria_WithContains_FiltersByRegex()
    {
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "Bc") };

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.GetList(parameters, session.Object, CancellationToken.None);

        query.Verify(t => t.WhereRegex("Name", "(?i)bc"), Times.Once);
    }

    [Test]
    public async Task GetListAsync_ByFilterCriteria_WhenWaitingForNonStaleResults_WaitsWithTimeout()
    {
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var timeout = TimeSpan.FromSeconds(3);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>(new QueryOptions(true, timeout));
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.GetList(parameters, session.Object, CancellationToken.None);

        query.Verify(t => t.WaitForNonStaleResults(timeout), Times.Once);
    }

    [Test]
    public async Task GetListAsync_ByFilterCriteria_WithDefaultOptions_DoesNotWaitForNonStaleResults()
    {
        var query = CreateQuery();
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>();
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        query.Setup(t => t.ToListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.GetList(parameters, session.Object, CancellationToken.None);

        query.Verify(t => t.WaitForNonStaleResults(It.IsAny<TimeSpan?>()), Times.Never);
    }

    [Test]
    public async Task GetListAsync_WhenCollectionAttributeIsNotApplied_ThrowsInvalidOperationException()
    {
        var query = new Mock<IAsyncDocumentQuery<WidgetDocument>>(MockBehavior.Strict);
        var session = CreateSession(query.Object);
        var handler = new RetrievalHandler<WidgetDocument, String, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.GetList(session.Object, CancellationToken.None));
    }

    [Test]
    public async Task GetAsync_ById_ReturnsCopyOfTrackedDocument()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var stored = new SurLaTableDocument { Identifier = "surlatables/1-A", Name = "ABC", Tags = ["a"] };
        var conversions = 0;

        store.BeforeConversionToEntity += (_, _) => conversions++;
        await session.StoreAsync(stored, "surlatables/1-A", CancellationToken.None);

        var found = await new RetrievalHandler<SurLaTableDocument, String, IAsyncDocumentSession>().Get("surlatables/1-A", session, CancellationToken.None) ?? throw new AssertionException("Document not found.");

        found.Name = "changed";
        found.Tags.Add("b");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(found, Is.Not.SameAs(stored));
            Assert.That(found.Identifier, Is.EqualTo("surlatables/1-A"));
            Assert.That(stored.Name, Is.EqualTo("ABC"));
            Assert.That(stored.Tags, Is.EqualTo(new[] { "a" }));
            Assert.That(session.Advanced.IsLoaded("surlatables/1-A"), Is.True);
            Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
            Assert.That(conversions, Is.Zero);
        }
    }

    private static Mock<IAsyncDocumentQuery<SurLaTableDocument>> CreateQuery()
    {
        var query = new Mock<IAsyncDocumentQuery<SurLaTableDocument>>(MockBehavior.Strict);

        query.Setup(t => t.WaitForNonStaleResults(It.IsAny<TimeSpan?>())).Returns(query.Object);
        query.Setup(t => t.WhereEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);
        query.Setup(t => t.WhereNotEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);
        query.Setup(t => t.WhereRegex(It.IsAny<String>(), It.IsAny<String>())).Returns(query.Object);

        return query;
    }

    private static Mock<IAsyncDocumentSession> CreateSession<TDocument>(IAsyncDocumentQuery<TDocument> query)
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var session = new Mock<IAsyncDocumentSession>();
        var store = new Mock<IDocumentStore>();

        store.Setup(t => t.Conventions).Returns(new DocumentConventions());
        advanced.Setup(t => t.AsyncDocumentQuery<TDocument>(It.IsAny<String>(), It.IsAny<String>(), It.IsAny<Boolean>())).Returns(query);
        advanced.Setup(t => t.DocumentStore).Returns(store.Object);
        session.Setup(t => t.Advanced).Returns(advanced.Object);

        return session;
    }

    [Database("Inventory")]
    public record InventoryDocument : DomainEntityBase<String>;

    public record SurLaTableDocument : DomainEntityBase<String>
    {
        public String? Name { get; set; }

        public List<String> Tags { get; set; } = [];
    }

    [Collection("Widgets")]
    public record WidgetDocument : DomainEntityBase<String>;
}
