using System.Globalization;
using Moq;
using NUnit.Framework;
using Raven.Client.Documents;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Extensions;

public class DocumentModelExtensionsTests
{
    [Test]
    public void GetCollectionName_WithCollectionAttribute_ReturnsAttributeName()
    {
        Assert.That(typeof(CollectionDocument).GetCollectionName(), Is.EqualTo("Widgets"));
    }

    [Test]
    public void GetCollectionName_WithoutCollectionAttribute_ReturnsRavenDbDefault()
    {
        Assert.That(typeof(Document).GetCollectionName(), Is.EqualTo(DocumentConventions.DefaultGetCollectionName(typeof(Document))));
    }

    [Test]
    public void GetDatabaseName_WithDatabaseAttribute_ReturnsAttributeName()
    {
        Assert.That(typeof(DatabaseDocument).GetDatabaseName(), Is.EqualTo("Inventory"));
    }

    [Test]
    public void GetDatabaseName_WithoutDatabaseAttribute_ReturnsNull()
    {
        Assert.That(typeof(Document).GetDatabaseName(), Is.Null);
    }

    [Test]
    public void GetIdentifier_WithGuidDocumentId_ReturnsGuid()
    {
        var identifier = Guid.NewGuid();
        var document = new Document { Id = identifier.ToString() };

        Assert.That(document.GetIdentifier<Document, Guid>(), Is.EqualTo(identifier));
    }

    [Test]
    public void GetIdentifier_WithInt32DocumentId_ReturnsInt32()
    {
        var document = new Document { Id = "-42" };

        Assert.That(document.GetIdentifier<Document, Int32>(), Is.EqualTo(-42));
    }

    [Test]
    public void GetIdentifier_WithStringDocumentId_ReturnsString()
    {
        var document = new Document { Id = "documents/1-A" };

        Assert.That(document.GetIdentifier<Document, String>(), Is.EqualTo("documents/1-A"));
    }

    [Test]
    public void GetIdentifier_WithUnconvertibleDocumentId_ThrowsInvalidOperationException()
    {
        var document = new Document { Id = "documents/1-A" };

        var exception = Assert.Throws<InvalidOperationException>(() => document.GetIdentifier<Document, Int32>());

        Assert.That(exception.InnerException, Is.Not.Null);
    }

    [Test]
    public void GetIdentifier_WithUnsetDocumentId_ReturnsDefault()
    {
        var document = new Document();

        Assert.That(document.GetIdentifier<Document, Guid>(), Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void GetIdentifier_WithNonStringIdProperty_ThrowsInvalidOperationException()
    {
        var document = new GuidDocument { Id = Guid.NewGuid() };

        Assert.Throws<InvalidOperationException>(() => document.GetIdentifier<GuidDocument, Guid>());
    }

    [Test]
    public void IdentifierMethods_WithFindIdentityPropertyConvention_UseFoundProperty()
    {
        var conventions = new DocumentConventions { FindIdentityProperty = t => t.Name == nameof(KeyedDocument.Key) };
        var document = new KeyedDocument { Id = "other" };

        document.SetDocumentId(42, conventions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(document.Key, Is.EqualTo("KeyedDocuments/42"));
            Assert.That(document.Id, Is.EqualTo("other"));
            Assert.That(document.GetIdentifier<KeyedDocument, Int32>(conventions), Is.EqualTo(42));
        }
    }

    [Test]
    public void SetDocumentId_WithGuidIdentifier_SetsStringDocumentId()
    {
        var identifier = Guid.NewGuid();
        var document = new Document();

        document.SetDocumentId(identifier);

        Assert.That(document.Id, Is.EqualTo($"documents/{identifier:D}"));
    }

    [Test]
    public void SetDocumentId_WithNonStringIdProperty_ThrowsInvalidOperationException()
    {
        var document = new GuidDocument();

        Assert.Throws<InvalidOperationException>(() => document.SetDocumentId(Guid.NewGuid()));
    }

    [Test]
    public void ThrowIfSessionMismatch_WhenCollectionAttributeIsApplied_DoesNotThrow()
    {
        var session = CreateSession(new DocumentConventions().UseCollectionAttributes());

        Assert.DoesNotThrow(() => typeof(CollectionDocument).ThrowIfSessionMismatch(session.Object));
    }

    [Test]
    public void ThrowIfSessionMismatch_WhenCollectionAttributeIsNotApplied_ThrowsInvalidOperationException()
    {
        var session = CreateSession(new DocumentConventions());

        var exception = Assert.Throws<InvalidOperationException>(() => typeof(CollectionDocument).ThrowIfSessionMismatch(session.Object));

        Assert.That(exception.Message, Does.Contain(nameof(DocumentModelExtensions.UseCollectionAttributes)));
    }

    [Test]
    public void ThrowIfSessionMismatch_WhenDatabaseDiffers_ThrowsInvalidOperationException()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession();

        Assert.Throws<InvalidOperationException>(() => typeof(DatabaseDocument).ThrowIfSessionMismatch(session));
    }

    [Test]
    public void ThrowIfSessionMismatch_WhenDatabaseMatchesIgnoringCase_DoesNotThrow()
    {
        using var store = new OfflineDocumentStore("Default");
        using var session = store.OpenAsyncSession("inventory");

        Assert.DoesNotThrow(() => typeof(DatabaseDocument).ThrowIfSessionMismatch(session));
    }

    [Test]
    public void ThrowIfSessionMismatch_WhenSessionDoesNotReportDatabase_ThrowsInvalidOperationException()
    {
        var session = CreateSession(new DocumentConventions());

        Assert.Throws<InvalidOperationException>(() => typeof(DatabaseDocument).ThrowIfSessionMismatch(session.Object));
    }

    [Test]
    public void ThrowIfSessionMismatch_WithoutAttributes_DoesNotReadTheStore()
    {
        var session = new Mock<IAsyncDocumentSession>(MockBehavior.Strict);

        Assert.DoesNotThrow(() => typeof(Document).ThrowIfSessionMismatch(session.Object));
    }

    [Test]
    public void ToDocumentId_UsesInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            Assert.That(1.5m.ToDocumentId(typeof(Document)), Is.EqualTo("documents/1.5"));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void ToDocumentId_ThenGetIdentifier_RoundTripsGuid()
    {
        var identifier = Guid.NewGuid();
        var document = new Document { Id = identifier.ToDocumentId(typeof(Document)) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(document.Id, Is.EqualTo($"documents/{identifier}"));
            Assert.That(document.GetIdentifier<Document, Guid>(), Is.EqualTo(identifier));
        }
    }

    [Test]
    public void UseCollectionAttributes_KeepsExistingConventionForOtherTypes()
    {
        var conventions = new DocumentConventions { FindCollectionName = t => "Custom" + t.Name };

        conventions.UseCollectionAttributes();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(conventions.GetCollectionName(typeof(CollectionDocument)), Is.EqualTo("Widgets"));
            Assert.That(conventions.GetCollectionName(typeof(Document)), Is.EqualTo("CustomDocument"));
        }
    }

    [Test]
    public void UseCollectionAttributes_UsesAttributeName()
    {
        var conventions = new DocumentConventions().UseCollectionAttributes();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(conventions.GetCollectionName(typeof(CollectionDocument)), Is.EqualTo("Widgets"));
            Assert.That(conventions.GetCollectionName(typeof(Document)), Is.EqualTo(DocumentConventions.DefaultGetCollectionName(typeof(Document))));
        }
    }

    private static Mock<IAsyncDocumentSession> CreateSession(DocumentConventions conventions)
    {
        var advanced = new Mock<IAsyncAdvancedSessionOperations>();
        var session = new Mock<IAsyncDocumentSession>();
        var store = new Mock<IDocumentStore>();

        store.Setup(t => t.Conventions).Returns(conventions);
        advanced.Setup(t => t.DocumentStore).Returns(store.Object);
        session.Setup(t => t.Advanced).Returns(advanced.Object);

        return session;
    }

    [Collection("Widgets")]
    public class CollectionDocument
    {
        public String? Id { get; set; }
    }

    [Database("Inventory")]
    public class DatabaseDocument
    {
        public String? Id { get; set; }
    }

    public class Document
    {
        public String? Id { get; set; }
    }

    public class GuidDocument
    {
        public Guid Id { get; set; }
    }

    public class KeyedDocument
    {
        public String? Id { get; set; }

        public String? Key { get; set; }
    }

    [Test]
    public void ToDocumentId_WithWrappedIdentifier_UsesWrappedValue()
    {
        var value = Guid.NewGuid();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(new BookKey(value).ToDocumentId(typeof(BookDocument)), Is.EqualTo($"BookDocuments/{value}"));
            Assert.That(new ShelfKey(Shelf.Upper).ToDocumentId(typeof(BookDocument)), Is.EqualTo("BookDocuments/Upper"));
            Assert.That(new BookDocument { Id = $"BookDocuments/{value}" }.GetIdentifier<BookDocument, BookKey>(), Is.EqualTo(new BookKey(value)));
            Assert.That(new BookDocument { Id = value.ToString() }.GetIdentifier<BookDocument, BookKey>(), Is.EqualTo(new BookKey(value)));
            Assert.That(new BookDocument { Id = "Upper" }.GetIdentifier<BookDocument, ShelfKey>(), Is.EqualTo(new ShelfKey(Shelf.Upper)));
        }
    }

    [Test]
    public void ToDocumentId_WithIdentifierThatHasNoStringForm_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new PairKey(1, 2).ToDocumentId(typeof(BookDocument)));

        Assert.That(exception?.Message, Does.Contain(nameof(PairKey)));
    }

    [Test]
    public void GetIdentifier_WithWrappedIdentifierAndInvalidId_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => new BookDocument { Id = "books/1-A" }.GetIdentifier<BookDocument, BookKey>());
    }

    [Test]
    public void ToDocumentId_WithNonStringIdentifiers_KeepsCollectionsApart()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(5.ToDocumentId(typeof(Document)), Is.Not.EqualTo(5.ToDocumentId(typeof(BookDocument))));
            Assert.That(5.ToDocumentId(typeof(CollectionDocument)), Is.EqualTo("widgets/5"));
            Assert.That(new DocumentConventions().GetCollectionName(typeof(CollectionDocument)), Is.Not.EqualTo("Widgets"));
        }
    }

    [Test]
    public void ToDocumentId_WithTextIdentifiers_UsesTextAsGiven()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That("customers/1-A".ToDocumentId(typeof(Document)), Is.EqualTo("customers/1-A"));
            Assert.That(new NameKey("orders/7").ToDocumentId(typeof(Document)), Is.EqualTo("orders/7"));
            Assert.That(new Document { Id = "orders/7" }.GetIdentifier<Document, NameKey>(), Is.EqualTo(new NameKey("orders/7")));
        }
    }

    [Test]
    public void ToDocumentId_WithStoreConventions_UsesTheirPrefix()
    {
        var conventions = new DocumentConventions { FindCollectionName = _ => "Customers", TransformTypeCollectionNameToDocumentIdPrefix = t => t.ToUpperInvariant() };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(5.ToDocumentId(typeof(Document), conventions), Is.EqualTo("CUSTOMERS/5"));
            Assert.That(new Document { Id = "customers/5" }.GetIdentifier<Document, Int32>(conventions), Is.EqualTo(5));
        }
    }

    public enum Shelf
    {
        Lower,
        Upper
    }

    public class BookDocument
    {
        public String? Id { get; set; }
    }

    public readonly record struct BookKey(Guid Value);

    public readonly record struct NameKey(String Value);

    public readonly record struct PairKey(Int32 First, Int32 Second);

    public readonly record struct ShelfKey(Shelf Value);
}
