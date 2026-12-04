using System.Globalization;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests.Extensions;

public class DocumentModelExtensionsTests
{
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
    public void SetDocumentId_WithGuidIdentifier_SetsStringDocumentId()
    {
        var identifier = Guid.NewGuid();
        var document = new Document();

        document.SetDocumentId(identifier);

        Assert.That(document.Id, Is.EqualTo(identifier.ToString("D")));
    }

    [Test]
    public void SetDocumentId_WithNonStringIdProperty_ThrowsInvalidOperationException()
    {
        var document = new GuidDocument();

        Assert.Throws<InvalidOperationException>(() => document.SetDocumentId(Guid.NewGuid()));
    }

    [Test]
    public void ToDocumentId_UsesInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            Assert.That(1.5m.ToDocumentId(), Is.EqualTo("1.5"));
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
        var document = new Document { Id = identifier.ToDocumentId() };

        Assert.That(document.GetIdentifier<Document, Guid>(), Is.EqualTo(identifier));
    }

    public class Document
    {
        public String? Id { get; set; }
    }

    public class GuidDocument
    {
        public Guid Id { get; set; }
    }
}
