using System.Runtime.CompilerServices;
using Moq;
using NUnit.Framework;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using Raven.Client.Json;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Handlers.Write;

public class RevisionHandlerTests
{
    [Test]
    public async Task Revise_AfterGetOfMappedDocument_ReplacesTrackedDocumentWithItsChangeVector()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var identifier = Guid.NewGuid();
        var tracked = new WidgetDocument { Id = WidgetId(identifier), Name = "old", Tags = { "a" } };

        advanced.Setup(t => t.GetChangeVectorFor<WidgetDocument>(tracked)).Returns("A:1");
        session.Setup(t => t.LoadAsync<WidgetDocument>(WidgetId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(tracked);

        var revised = await handler.Revise(new Widget { Identifier = identifier, Name = "new", Tags = ["b"] }, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(revised.Name, Is.EqualTo("new"));
            Assert.That(tracked.Name, Is.EqualTo("old"));
            advanced.Verify(t => t.Evict<WidgetDocument>(tracked), Times.Once);
            session.Verify(t => t.StoreAsync(It.Is<WidgetDocument>(d => d.Name == "new" && d.Id == WidgetId(identifier) && d.Tags.SequenceEqual(new[] { "b" })), "A:1", WidgetId(identifier), It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task Revise_CarriesStoredMetadataAndCollectionOver()
    {
        var (session, _, metadata) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var identifier = Guid.NewGuid();
        var tracked = new SpecialWidgetDocument { Id = WidgetId(identifier), Name = "old" };
        var stored = default(WidgetDocument?);

        metadata.Add(tracked, new MetadataAsDictionary { ["@collection"] = "SpecialWidgetDocuments", ["Raven-Clr-Type"] = "Special", ["@expires"] = "2030-01-01T00:00:00.0000000Z", ["custom"] = "x" });
        session.Setup(t => t.LoadAsync<WidgetDocument>(WidgetId(identifier), It.IsAny<CancellationToken>())).ReturnsAsync(tracked);
        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Callback<Object, String, String, CancellationToken>((document, _, _, _) => stored = SeedMetadata(metadata, (WidgetDocument) document)).Returns(Task.CompletedTask);

        await handler.Revise(new Widget { Identifier = identifier, Name = "new" }, session.Object, CancellationToken.None);

        Assert.That(stored, Is.Not.Null);

        var replaced = metadata.GetValue(stored, _ => new MetadataAsDictionary());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(replaced["@collection"], Is.EqualTo("SpecialWidgetDocuments"));
            Assert.That(replaced["Raven-Clr-Type"], Is.EqualTo("Widget"));
            Assert.That(replaced["@expires"], Is.EqualTo("2030-01-01T00:00:00.0000000Z"));
            Assert.That(replaced["custom"], Is.EqualTo("x"));
        }
    }

    [Test]
    public async Task Revise_WhenTrackedDocumentIsPendingCreate_KeepsMustNotExistCheck()
    {
        var (session, _, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var pending = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A", Name = "old" };
        var entity = new Gadget { Identifier = "gadgets/1-A", Name = "new" };

        session.Setup(t => t.LoadAsync<Gadget>("gadgets/1-A", It.IsAny<CancellationToken>())).ReturnsAsync(pending);

        await handler.Revise(entity, session.Object, CancellationToken.None);

        session.Verify(t => t.StoreAsync(It.Is<Gadget>(g => ReferenceEquals(g, entity)), String.Empty, "gadgets/1-A", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Revise_WithTrackedEntity_LeavesItTracked()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var entity = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A", Name = "new" };

        session.Setup(t => t.LoadAsync<Gadget>("gadgets/1-A", It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var revised = await handler.Revise(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(revised, Is.SameAs(entity));
            advanced.Verify(t => t.Evict(It.IsAny<Gadget>()), Times.Never);
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Revise_WithUntrackedEntity_ReplacesLoadedDocumentWithEntity()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var loaded = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A", Name = "old" };
        var entity = new Gadget { Identifier = "gadgets/1-A", Name = "new" };

        advanced.Setup(t => t.GetChangeVectorFor(loaded)).Returns("A:1");
        session.Setup(t => t.LoadAsync<Gadget>("gadgets/1-A", It.IsAny<CancellationToken>())).ReturnsAsync(loaded);

        await handler.Revise(entity, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(loaded.Name, Is.EqualTo("old"));
            Assert.That(entity.Id, Is.EqualTo("gadgets/1-A"));
            advanced.Verify(t => t.Evict(It.Is<Gadget>(g => ReferenceEquals(g, loaded))), Times.Once);
            session.Verify(t => t.StoreAsync(It.Is<Gadget>(g => ReferenceEquals(g, entity)), "A:1", "gadgets/1-A", It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task Revise_WhenDocumentIsMissing_ThrowsRevisionException()
    {
        var (session, _, _) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var identifier = Guid.NewGuid();

        await Assert.ThrowsAsync<RevisionException<Widget, Guid>>(async () => await handler.Revise(new Widget { Identifier = identifier }, session.Object, CancellationToken.None));

        session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Revise_WhenMappedDocumentIsTrackedUnderAnotherId_ThrowsRevisionException()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var loaded = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A" };
        var entity = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/2-A", Name = "copy" };

        advanced.Setup(t => t.GetDocumentId(It.Is<Object>(o => ReferenceEquals(o, entity)))).Returns("gadgets/2-A");
        session.Setup(t => t.LoadAsync<Gadget>("gadgets/1-A", It.IsAny<CancellationToken>())).ReturnsAsync(loaded);

        await Assert.ThrowsAsync<RevisionException<Gadget, String>>(async () => await handler.Revise(entity, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            advanced.Verify(t => t.Evict(It.IsAny<Gadget>()), Times.Never);
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Revise_Batch_LoadsDocumentsInOneRequestAndReplacesThem()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var first = new WidgetDocument { Id = WidgetId(Guid.NewGuid()), Name = "old" };
        var second = new WidgetDocument { Id = WidgetId(Guid.NewGuid()), Name = "old" };
        var entities = new[] { new Widget { Identifier = GuidOf(first), Name = "one" }, new Widget { Identifier = GuidOf(second), Name = "two" } };

        session.Setup(t => t.LoadAsync<WidgetDocument>(It.IsAny<IEnumerable<String>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<String, WidgetDocument> { [first.Id] = first, [second.Id] = second });

        await handler.Revise(entities, session.Object, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            session.Verify(t => t.LoadAsync<WidgetDocument>(It.Is<IEnumerable<String>>(ids => ids.SequenceEqual(new[] { first.Id, second.Id })), It.IsAny<CancellationToken>()), Times.Once);
            session.Verify(t => t.LoadAsync<WidgetDocument>(It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
            advanced.Verify(t => t.Evict<WidgetDocument>(first), Times.Once);
            advanced.Verify(t => t.Evict<WidgetDocument>(second), Times.Once);
            session.Verify(t => t.StoreAsync(It.Is<WidgetDocument>(d => d.Name == "one"), It.IsAny<String>(), first.Id, It.IsAny<CancellationToken>()), Times.Once);
            session.Verify(t => t.StoreAsync(It.Is<WidgetDocument>(d => d.Name == "two"), It.IsAny<String>(), second.Id, It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public async Task Revise_Batch_WhenOneDocumentIsMissing_ThrowsBeforeChangingAny()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var first = new WidgetDocument { Id = WidgetId(Guid.NewGuid()), Name = "old" };
        var missing = Guid.NewGuid();
        var entities = new[] { new Widget { Identifier = GuidOf(first), Name = "one" }, new Widget { Identifier = missing, Name = "two" } };

        session.Setup(t => t.LoadAsync<WidgetDocument>(It.IsAny<IEnumerable<String>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<String, WidgetDocument> { [first.Id] = first });

        var exception = await Assert.ThrowsAsync<RevisionException<Widget, Guid>>(async () => await handler.Revise(entities, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception?.Message, Does.Contain(missing.ToString()));
            advanced.Verify(t => t.Evict(It.IsAny<WidgetDocument>()), Times.Never);
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Revise_Batch_WithDuplicateIdentifiers_ThrowsBeforeLoading()
    {
        var (session, _, _) = CreateSession();
        var handler = new RevisionHandler<Widget, Guid, IAsyncDocumentSession, WidgetDocument>(mapper: CreateMapper().Object);
        var identifier = Guid.NewGuid();
        var entities = new[] { new Widget { Identifier = identifier, Name = "one" }, new Widget { Identifier = identifier, Name = "two" } };

        await Assert.ThrowsAsync<RevisionException<Widget, Guid>>(async () => await handler.Revise(entities, session.Object, CancellationToken.None));

        session.Verify(t => t.LoadAsync<WidgetDocument>(It.IsAny<IEnumerable<String>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Revise_Batch_WhenMappedDocumentIsTracked_ThrowsBeforeChangingAny()
    {
        var (session, advanced, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var first = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A" };
        var second = new Gadget { Identifier = "gadgets/2-A", Id = "gadgets/2-A" };
        var entities = new[] { new Gadget { Identifier = "gadgets/1-A", Name = "one" }, new Gadget { Identifier = "gadgets/2-A", Id = "gadgets/3-A", Name = "two" } };

        advanced.Setup(t => t.GetDocumentId(It.Is<Object>(o => ReferenceEquals(o, entities[1])))).Returns("gadgets/3-A");
        session.Setup(t => t.LoadAsync<Gadget>(It.IsAny<IEnumerable<String>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<String, Gadget> { ["gadgets/1-A"] = first, ["gadgets/2-A"] = second });

        await Assert.ThrowsAsync<RevisionException<Gadget, String>>(async () => await handler.Revise(entities, session.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            advanced.Verify(t => t.Evict(It.IsAny<Gadget>()), Times.Never);
            session.Verify(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Revise_UnderBlockedSynchronizationContext_DoesNotDeadlock()
    {
        var (session, _, _) = CreateSession();
        var handler = new RevisionHandler<Gadget, String, IAsyncDocumentSession>();
        var context = new BlockedSynchronizationContext();
        var loaded = new Gadget { Identifier = "gadgets/1-A", Id = "gadgets/1-A" };

        session.Setup(t => t.LoadAsync<Gadget>(It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20).ContinueWith(_ => loaded, TaskScheduler.Default));
        session.Setup(t => t.LoadAsync<Gadget>(It.IsAny<IEnumerable<String>>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20).ContinueWith(_ => new Dictionary<String, Gadget>(StringComparer.OrdinalIgnoreCase) { ["gadgets/1-A"] = loaded }, TaskScheduler.Default));
        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(() => Task.Delay(20));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Run(() => handler.Revise(new Gadget { Identifier = "gadgets/1-A", Name = "one" }, session.Object)), Is.True);
            Assert.That(context.Run(() => handler.Revise([new Gadget { Identifier = "gadgets/1-A", Name = "two" }], session.Object)), Is.True);
        }
    }

    private static Mock<IMapper> CreateMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<WidgetDocument>(It.IsAny<Object>())).Returns<Object>(source => ToDocument((Widget) source));
        mapper.Setup(t => t.Map<IReadOnlyCollection<WidgetDocument>>(It.IsAny<Object>())).Returns<Object>(source => ((IEnumerable<Widget>) source).Select(ToDocument).ToList());

        return mapper;
    }

    private static (Mock<IAsyncDocumentSession> Session, Mock<IAsyncAdvancedSessionOperations> Advanced, ConditionalWeakTable<Object, MetadataAsDictionary> Metadata) CreateSession()
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var metadata = new ConditionalWeakTable<Object, MetadataAsDictionary>();
        var session = new Mock<IAsyncDocumentSession>();

        advanced.Setup(t => t.GetMetadataFor(It.IsAny<It.IsAnyType>())).Returns(new InvocationFunc(invocation => invocation.Arguments[0] is { } instance ? metadata.GetValue(instance, _ => new MetadataAsDictionary()) : new MetadataAsDictionary()));
        advanced.Setup(t => t.DocumentStore.Conventions).Returns(new DocumentConventions());
        session.Setup(t => t.Advanced).Returns(advanced.Object);
        session.Setup(t => t.StoreAsync(It.IsAny<Object>(), It.IsAny<String>(), It.IsAny<String>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        return (session, advanced, metadata);
    }

    private static Guid GuidOf(WidgetDocument document)
    {
        return document.GetIdentifier<WidgetDocument, Guid>();
    }

    private static WidgetDocument SeedMetadata(ConditionalWeakTable<Object, MetadataAsDictionary> metadata, WidgetDocument document)
    {
        metadata.AddOrUpdate(document, new MetadataAsDictionary { ["@collection"] = "WidgetDocuments", ["Raven-Clr-Type"] = "Widget" });

        return document;
    }

    private static WidgetDocument ToDocument(Widget widget)
    {
        var document = new WidgetDocument { Name = widget.Name, RevisionMoment = widget.RevisionMoment };

        document.Tags.AddRange(widget.Tags);

        return document;
    }

    private static String WidgetId(Guid identifier)
    {
        return identifier.ToDocumentId(typeof(WidgetDocument));
    }

    [Test]
    public async Task Revise_WhenSessionDatabaseDiffers_ThrowsInvalidOperationExceptionWithoutLoading()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new RevisionHandler<InventoryGadget, String, IAsyncDocumentSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Revise(new InventoryGadget { Identifier = "inventorygadgets/1" }, session, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Advanced.HasChanges, Is.False);
            Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
        }
    }

    [Test]
    public async Task ReviseBatch_WhenSessionDatabaseDiffers_ThrowsInvalidOperationExceptionWithoutLoading()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();
        var handler = new RevisionHandler<InventoryGadget, String, IAsyncDocumentSession>();
        var entities = new[] { new InventoryGadget { Identifier = "inventorygadgets/1" }, new InventoryGadget { Identifier = "inventorygadgets/2" } };

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Revise(entities, session, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Advanced.HasChanges, Is.False);
            Assert.That(session.Advanced.NumberOfRequests, Is.Zero);
        }
    }

    public record Gadget : DomainEntityBase<String>, IRevisionMoment
    {
        public String? Id { get; set; }

        public String? Name { get; set; }

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    [Database("Inventory")]
    public record InventoryGadget : DomainEntityBase<String>, IRevisionMoment
    {
        public String? Id { get; set; }

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public class SpecialWidgetDocument : WidgetDocument;

    public record Widget : DomainEntityBase<Guid>, IRevisionMoment
    {
        public String? Name { get; set; }

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public List<String> Tags { get; set; } = [];
    }

    public class WidgetDocument
    {
        public String? Id { get; set; }

        public String? Name { get; set; }

        public DateTimeOffset RevisionMoment { get; set; }

        public List<String> Tags { get; } = [];
    }
}
