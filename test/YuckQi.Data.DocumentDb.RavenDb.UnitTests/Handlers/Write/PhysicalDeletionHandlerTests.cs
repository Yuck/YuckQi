using Moq;
using NUnit.Framework;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Handlers.Write;

public class PhysicalDeletionHandlerTests
{
    [Test]
    public async Task Delete_WhenDocumentIsMissing_ThrowsPhysicalDeletionException()
    {
        var (session, advanced) = CreateSession();
        var handler = new PhysicalDeletionHandler<Gizmo, Guid, IAsyncDocumentSession>();
        var identifier = Guid.NewGuid();

        advanced.Setup(t => t.ExistsAsync(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<PhysicalDeletionException<Gizmo, Guid>>(async () => await handler.Delete(new Gizmo { Identifier = identifier }, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.Delete(It.IsAny<String>()), Times.Never);
            session.Verify(t => t.Delete(It.IsAny<Gizmo>()), Times.Never);
        }
    }

    [Test]
    public async Task Delete_WhenDocumentIsNotLoaded_DeletesById()
    {
        var (session, advanced) = CreateSession();
        var handler = new PhysicalDeletionHandler<Gizmo, Guid, IAsyncDocumentSession>();
        var identifier = Guid.NewGuid();

        advanced.Setup(t => t.ExistsAsync(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await handler.Delete(new Gizmo { Identifier = identifier }, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.Delete(GizmoId(identifier)), Times.Once);
            session.Verify(t => t.LoadAsync<Gizmo>(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Delete_WhenDocumentIsLoaded_DeletesTrackedInstance()
    {
        var (session, advanced) = CreateSession();
        var handler = new PhysicalDeletionHandler<Gizmo, Guid, IAsyncDocumentSession>();
        var identifier = Guid.NewGuid();
        var tracked = new Gizmo { Identifier = identifier, Name = "changed" };

        advanced.Setup(t => t.ExistsAsync(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        advanced.Setup(t => t.IsLoaded(GizmoId(identifier))).Returns(true);
        session.Setup(t => t.LoadAsync<Object>(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(tracked);

        await handler.Delete(new Gizmo { Identifier = identifier }, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.Delete(It.Is<Object>(o => ReferenceEquals(o, tracked))), Times.Once);
            session.Verify(t => t.Delete(It.IsAny<String>()), Times.Never);
        }
    }

    [Test]
    public async Task Delete_WhenDocumentIsLoadedAsAnotherType_DeletesTrackedInstance()
    {
        var (session, advanced) = CreateSession();
        var handler = new PhysicalDeletionHandler<Gizmo, Guid, IAsyncDocumentSession>();
        var identifier = Guid.NewGuid();
        var tracked = new Widget { Id = GizmoId(identifier) };

        advanced.Setup(t => t.ExistsAsync(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        advanced.Setup(t => t.IsLoaded(GizmoId(identifier))).Returns(true);
        session.Setup(t => t.LoadAsync<Object>(GizmoId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(tracked);

        await handler.Delete(new Gizmo { Identifier = identifier }, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.Delete(It.Is<Object>(o => ReferenceEquals(o, tracked))), Times.Once);
            session.Verify(t => t.LoadAsync<Gizmo>(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Delete_UnderBlockedSynchronizationContext_DoesNotDeadlock()
    {
        var (session, advanced) = CreateSession();
        var handler = new PhysicalDeletionHandler<Gizmo, Guid, IAsyncDocumentSession>();
        var context = new BlockedSynchronizationContext();

        advanced.Setup(t => t.ExistsAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20).ContinueWith(_ => true, TaskScheduler.Default));

        Assert.That(context.Run(() => handler.Delete(new Gizmo { Identifier = Guid.NewGuid() }, session.Object)), Is.True);
    }

    [Test]
    public async Task Delete_WhenSessionDatabaseDiffers_ThrowsInvalidOperationExceptionWithoutDeleting()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new PhysicalDeletionHandler<InventoryGizmo, Guid, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Delete(new InventoryGizmo { Identifier = Guid.NewGuid() }, session, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Advanced.HasChanges, Is.False);
            Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
        }
    }

    private static (Mock<IAsyncDocumentSession> Session, Mock<IAsyncAdvancedSessionOperations> Advanced) CreateSession()
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var session = new Mock<IAsyncDocumentSession>();

        advanced.Setup(t => t.DocumentStore.Conventions).Returns(new DocumentConventions());
        session.Setup(t => t.Advanced).Returns(advanced.Object);

        return (session, advanced);
    }

    private static String GizmoId(Guid identifier)
    {
        return identifier.ToDocumentId(typeof(Gizmo));
    }

    public record Gizmo : DomainEntityBase<Guid>
    {
        public String? Id { get; set; }

        public String? Name { get; set; }
    }

    [Database("Inventory")]
    public record InventoryGizmo : DomainEntityBase<Guid>
    {
        public String? Id { get; set; }
    }

    public class Widget
    {
        public String? Id { get; set; }
    }
}
