using Moq;
using NUnit.Framework;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Read;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Handlers.Write;

public class CreationHandlerTests
{
    [Test]
    public async Task Create_WithStringIdentifier_StoresDocumentWithIdentifierAndEmptyChangeVector()
    {
        var (session, _) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entity = new StringDocument { Identifier = "surlatables/abc" };

        var created = await handler.Create(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Identifier, Is.EqualTo("surlatables/abc"));
            Assert.That(entity.Id, Is.EqualTo("surlatables/abc"));
            session.Verify(t => t.StoreAsync(entity, String.Empty, "surlatables/abc", It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task Create_WithGuidIdentifier_StoresStringDocumentIdAndReturnsGuid()
    {
        var (session, _) = CreateSession();
        var handler = new CreationHandler<GuidDocument, Guid, IAsyncDocumentSession>();
        var identifier = Guid.NewGuid();
        var entity = new GuidDocument { Identifier = identifier };

        var created = await handler.Create(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Identifier, Is.EqualTo(identifier));
            Assert.That(entity.Id, Is.EqualTo($"GuidDocuments/{identifier}"));
            session.Verify(t => t.StoreAsync(entity, String.Empty, $"GuidDocuments/{identifier}", It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task CreateThenGet_WithGuidIdentifier_RoundTrips()
    {
        var (session, _) = CreateSession();
        var documents = TrackStoredDocuments<GuidDocument>(session);
        var identifier = Guid.NewGuid();

        await new CreationHandler<GuidDocument, Guid, IAsyncDocumentSession>().Create(new GuidDocument { Identifier = identifier }, session.Object, CancellationToken.None);

        var found = await new RetrievalHandler<GuidDocument, Guid, IAsyncDocumentSession>().Get(identifier, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(documents.Keys, Is.EquivalentTo(new[] { $"GuidDocuments/{identifier}" }));
            Assert.That(found?.Identifier, Is.EqualTo(identifier));
        }
    }

    [Test]
    public async Task CreateThenGet_WithInt32Identifier_RoundTrips()
    {
        var (session, _) = CreateSession();
        var documents = TrackStoredDocuments<Int32Document>(session);

        await new CreationHandler<Int32Document, Int32, IAsyncDocumentSession>().Create(new Int32Document { Identifier = 42 }, session.Object, CancellationToken.None);

        var found = await new RetrievalHandler<Int32Document, Int32, IAsyncDocumentSession>().Get(42, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(documents.Keys, Is.EquivalentTo(new[] { "Int32Documents/42" }));
            Assert.That(found?.Identifier, Is.EqualTo(42));
        }
    }

    [Test]
    public async Task Create_WhenDocumentExists_ThrowsCreationExceptionWithoutStoring()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entity = new StringDocument { Identifier = "surlatables/abc" };

        advanced.Setup(t => t.ExistsAsync("surlatables/abc", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entity, session.Object, CancellationToken.None));

        session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Create_WithUnsetStringIdentifier_LetsSessionAssignIdentifier()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entity = new StringDocument();
        var storedId = (String?) "unexpected";

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<CancellationToken>())).Callback<Object, CancellationToken>((document, token) => AssignId((StringDocument) document, "surlatables/1-A", out storedId)).Returns(Task.CompletedTask);

        var created = await handler.Create(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(storedId, Is.Null);
            Assert.That(created.Identifier, Is.EqualTo("surlatables/1-A"));
            advanced.Verify(t => t.ExistsAsync(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Create_WithUnsetValueTypeIdentifier_ConvertsSessionAssignedIdentifier()
    {
        var (session, _) = CreateSession();
        var handler = new CreationHandler<Int32Document, Int32, IAsyncDocumentSession>();
        var entity = new Int32Document();
        var storedId = (String?) "unexpected";

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<CancellationToken>())).Callback<Object, CancellationToken>((document, token) => AssignId((Int32Document) document, "7", out storedId)).Returns(Task.CompletedTask);

        var created = await handler.Create(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(storedId, Is.Null);
            Assert.That(created.Identifier, Is.EqualTo(7));
        }
    }

    [Test]
    public async Task Create_WhenSessionAssignsUnconvertibleIdentifier_EvictsDocumentAndThrowsCreationException()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<Int32Document, Int32, IAsyncDocumentSession>();
        var entity = new Int32Document();

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<CancellationToken>())).Callback<Object, CancellationToken>((document, token) => AssignId((Int32Document) document, "int32documents/1-A", out _)).Returns(Task.CompletedTask);

        var exception = await Assert.ThrowsAsync<CreationException<Int32Document>>(async () => await handler.Create(entity, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception.InnerException, Is.InstanceOf<InvalidOperationException>());
            advanced.Verify(t => t.Evict(entity), Times.Once);
        }
    }

    [Test]
    public async Task Create_WhenSessionLeavesIdentifierUnset_EvictsDocumentAndThrowsCreationException()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<Int32Document, Int32, IAsyncDocumentSession>();
        var entity = new Int32Document();

        await Assert.ThrowsAsync<CreationException<Int32Document>>(async () => await handler.Create(entity, session.Object, CancellationToken.None));

        advanced.Verify(t => t.Evict(entity), Times.Once);
    }

    [Test]
    public async Task Create_Batch_WhenOneDocumentExists_ThrowsBeforeStoringAny()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new StringDocument { Identifier = "a" }, new StringDocument { Identifier = "b" } };

        advanced.Setup(t => t.ExistsAsync("b", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entities, session.Object, CancellationToken.None));

        session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Create_Batch_WithDuplicateIdentifiers_ThrowsBeforeStoringAny()
    {
        var (session, _) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new StringDocument { Identifier = "a" }, new StringDocument { Identifier = "A" } };

        await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entities, session.Object, CancellationToken.None));

        session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Create_Batch_SetsIdentifiers()
    {
        var (session, _) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new StringDocument { Identifier = "a" }, new StringDocument() };

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<CancellationToken>())).Callback<Object, CancellationToken>((document, token) => AssignId((StringDocument) document, "surlatables/1-A", out _)).Returns(Task.CompletedTask);

        var created = (await handler.Create(entities, session.Object, CancellationToken.None)).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Select(t => t.Identifier), Is.EqualTo(new[] { "a", "surlatables/1-A" }));
            session.Verify(t => t.StoreAsync(entities[0], String.Empty, "a", It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task Create_Batch_WhenStoreFails_EvictsStoredDocuments()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new StringDocument { Identifier = "a" }, new StringDocument { Identifier = "b" }, new StringDocument { Identifier = "c" } };

        session.Setup(t => t.StoreAsync(entities[1], It.IsAny<String>(), "b", It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());

        var exception = await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entities, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception?.InnerException, Is.InstanceOf<InvalidOperationException>());
            advanced.Verify(t => t.Evict(entities[0]), Times.Once);
            advanced.Verify(t => t.Evict(entities[1]), Times.Once);
            session.Verify(t => t.StoreAsync(entities[2], It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Create_Batch_WhenLaterDocumentFails_LeavesEarlierIdentifiersUnset()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<Int32Document, Int32, IAsyncDocumentSession>();
        var entities = new[] { new Int32Document(), new Int32Document() };
        var assigned = new Queue<String>(["7", "int32documents/2-A"]);

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<CancellationToken>())).Callback<Object, CancellationToken>((document, token) => AssignId((Int32Document) document, assigned.Dequeue(), out _)).Returns(Task.CompletedTask);

        await Assert.ThrowsAsync<CreationException<Int32Document>>(async () => await handler.Create(entities, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Select(t => t.Identifier), Is.All.Zero);
            advanced.Verify(t => t.Evict(It.Is<Int32Document>(d => ReferenceEquals(d, entities[0]))), Times.Once);
            advanced.Verify(t => t.Evict(It.Is<Int32Document>(d => ReferenceEquals(d, entities[1]))), Times.Once);
        }
    }

    [Test]
    public async Task Create_Batch_WhenDocumentIsTracked_ThrowsBeforeStoringAny()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new StringDocument { Identifier = "a" }, new StringDocument { Identifier = "b" } };

        advanced.Setup(t => t.GetDocumentId(It.Is<Object>(o => ReferenceEquals(o, entities[1])))).Returns("z");

        await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entities, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
            advanced.Verify(t => t.Evict(It.IsAny<StringDocument>()), Times.Never);
        }
    }

    [Test]
    public async Task Create_WhenDocumentIsTracked_ThrowsCreationExceptionWithoutStoringOrEvicting()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entity = new StringDocument { Identifier = "b", Id = "a" };

        advanced.Setup(t => t.GetDocumentId(It.Is<Object>(o => ReferenceEquals(o, entity)))).Returns("a");

        await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entity, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entity.Id, Is.EqualTo("a"));
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
            advanced.Verify(t => t.Evict(It.IsAny<StringDocument>()), Times.Never);
        }
    }

    [Test]
    public async Task Create_WhenSessionRefusesToStore_ThrowsCreationException()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var entity = new StringDocument { Identifier = "a" };
        var refusal = new InvalidOperationException("Can't store document, there is a deferred command registered for this document in the session.");

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Throws(refusal);

        var exception = await Assert.ThrowsAsync<CreationException<StringDocument>>(async () => await handler.Create(entity, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception?.InnerException, Is.SameAs(refusal));
            advanced.Verify(t => t.Evict(entity), Times.Once);
        }
    }

    [Test]
    public void Create_UnderBlockedSynchronizationContext_DoesNotDeadlock()
    {
        var (session, advanced) = CreateSession();
        var handler = new CreationHandler<StringDocument, String, IAsyncDocumentSession>();
        var context = new BlockedSynchronizationContext();

        advanced.Setup(t => t.ExistsAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20).ContinueWith(_ => false, TaskScheduler.Default));
        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Run(() => handler.Create(new StringDocument { Identifier = "a" }, session.Object)), Is.True);
            Assert.That(context.Run(() => handler.Create([new StringDocument { Identifier = "b" }], session.Object)), Is.True);
        }
    }

    private static void AssignId(IIdentifiedDocument document, String id, out String? storedId)
    {
        storedId = document.Id;
        document.Id = id;
    }

    [Test]
    public async Task Create_WhenSessionDatabaseDiffers_ThrowsInvalidOperationExceptionWithoutStoring()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new CreationHandler<InventoryDocument, String, IAsyncDocumentSession>();
        var entity = new InventoryDocument { Identifier = "inventorydocuments/1" };

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Create(entity, session, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Advanced.HasChanges, Is.False);
            Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
        }
    }

    [Test]
    public async Task CreateBatch_WhenSessionDatabaseDiffers_ThrowsInvalidOperationExceptionWithoutStoring()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new CreationHandler<InventoryDocument, String, IAsyncDocumentSession>();
        var entities = new[] { new InventoryDocument { Identifier = "inventorydocuments/1" }, new InventoryDocument() };

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Create(entities, session, CancellationToken.None));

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

        advanced.Setup(t => t.ExistsAsync(It.IsAny<String>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        advanced.Setup(t => t.DocumentStore.Conventions).Returns(new DocumentConventions());
        session.Setup(t => t.Advanced).Returns(advanced.Object);
        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        return (session, advanced);
    }

    private static Dictionary<String, TDocument> TrackStoredDocuments<TDocument>(Mock<IAsyncDocumentSession> session) where TDocument : class
    {
        var documents = new Dictionary<String, TDocument>();

        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Callback<Object, String, String, CancellationToken>((document, _, id, _) => documents[id] = (TDocument) document).Returns(Task.CompletedTask);
        session.Setup(t => t.LoadAsync<TDocument>(It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns<String, CancellationToken>((id, _) => Task.FromResult(documents[id]));

        return documents;
    }

    public record GuidDocument : DomainEntityBase<Guid>, ICreationMoment, IIdentifiedDocument
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String? Id { get; set; }
    }

    [Database("Inventory")]
    public record InventoryDocument : DomainEntityBase<String>, ICreationMoment, IIdentifiedDocument
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String? Id { get; set; }
    }

    public interface IIdentifiedDocument
    {
        String? Id { get; set; }
    }

    public record Int32Document : DomainEntityBase<Int32>, ICreationMoment, IIdentifiedDocument
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String? Id { get; set; }
    }

    public record StringDocument : DomainEntityBase<String>, ICreationMoment, IIdentifiedDocument
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String? Id { get; set; }
    }
}
