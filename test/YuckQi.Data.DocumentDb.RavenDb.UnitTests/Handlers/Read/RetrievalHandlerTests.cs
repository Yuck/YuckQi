using Moq;
using NUnit.Framework;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;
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

    private static Mock<IAsyncDocumentQuery<SurLaTableDocument>> CreateQuery()
    {
        var query = new Mock<IAsyncDocumentQuery<SurLaTableDocument>>(MockBehavior.Strict);

        query.Setup(t => t.WhereEquals(It.IsAny<String>(), It.IsAny<Object>(), It.IsAny<Boolean>())).Returns(query.Object);

        return query;
    }

    private static Mock<IAsyncDocumentSession> CreateSession(IAsyncDocumentQuery<SurLaTableDocument> query)
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var session = new Mock<IAsyncDocumentSession>();

        advanced.Setup(t => t.AsyncDocumentQuery<SurLaTableDocument>(It.IsAny<String>(), It.IsAny<String>(), It.IsAny<Boolean>())).Returns(query);
        session.Setup(t => t.Advanced).Returns(advanced.Object);

        return session;
    }

    public record SurLaTableDocument : DomainEntityBase<String>
    {
        public String? Name { get; set; }
    }
}
