using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Handlers.Write;

public class RevisionHandlerTests
{
    private static readonly RevisionOptions AutoMoment = new(PropertyHandling.Auto);

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void OptionsConstructor_CreatesInstance()
    {
        var options = new RevisionOptions();
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(options);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Revise_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Revise(entity, null);
    }

    [Test]
    public void Revise_Batch_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Revise(entities, null);
    }

    [Test]
    public async Task Revise_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Revise(entity, null, CancellationToken.None);
    }

    [Test]
    public async Task Revise_Batch_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Revise(entities, null, CancellationToken.None);
    }

    [Test]
    public void Revise_Batch_WithUnsetRevisionMoment_ThrowsArgumentExceptionWithoutWriting()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentException>(() => handler.Revise(entities, scope.Object));
    }

    [Test]
    public async Task Revise_Batch_Async_WithUnsetRevisionMoment_ThrowsArgumentExceptionWithoutWriting()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.Revise(entities, scope.Object, CancellationToken.None));
    }

    [Test]
    public async Task Revise_Async_PutsItemOnlyWhenKeyExists()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };
        using var cancellation = new CancellationTokenSource();

        var revised = await handler.Revise(entity, scope.Object, cancellation.Token);

        Assert.That(revised, Is.SameAs(entity));
        Assert.That(entity.RevisionMoment, Is.Not.EqualTo(default(DateTimeOffset)));
        Assert.That(table.PutItems, Has.Count.EqualTo(1));
        Assert.That(table.PutItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key)"));
        Assert.That(table.PutItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier" }));
        Assert.That(table.PutItems[0].ExpressionAttributeValues, Is.Null.Or.Empty);
        Assert.That(table.PutItems[0].Item["Name"].S, Is.EqualTo("ABC"));
        Assert.That(table.Tokens, Is.EqualTo(new[] { cancellation.Token }));
    }

    [Test]
    public void Revise_WhenItemDoesNotExist_ThrowsRevisionException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("missing") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entity, scope.Object));
    }

    [Test]
    public async Task Revise_Async_WhenItemDoesNotExist_ThrowsRevisionException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("missing") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        await Assert.ThrowsAsync<RevisionException<SurLaTableDocument, Int32>>(async () => await handler.Revise(entity, scope.Object, CancellationToken.None));
    }

    [Test]
    public void Revise_WithVersionedDocument_ChecksAndIncrementsVersion()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new RevisionHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new VersionedDocument { Identifier = 7, Version = 3 };

        handler.Revise(entity, scope.Object);

        Assert.That(table.PutItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key) AND #version = :version"));
        Assert.That(table.PutItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier", ["#version"] = "Revision" }));
        Assert.That(table.PutItems[0].ExpressionAttributeValues[":version"].N, Is.EqualTo("3"));
        Assert.That(table.PutItems[0].Item["Revision"].N, Is.EqualTo("4"));
        Assert.That(entity.Version, Is.EqualTo(4));
    }

    [Test]
    public void Revise_WithVersionedDocument_WithoutVersion_RequiresStoredItemWithoutVersion()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new RevisionHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new VersionedDocument { Identifier = 7 };

        handler.Revise(entity, scope.Object);

        Assert.That(table.PutItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key) AND attribute_not_exists(#version)"));
        Assert.That(table.PutItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier", ["#version"] = "Revision" }));
        Assert.That(table.PutItems[0].ExpressionAttributeValues, Is.Null.Or.Empty);
        Assert.That(table.PutItems[0].Item["Revision"].N, Is.EqualTo("0"));
        Assert.That(entity.Version, Is.EqualTo(0));
    }

    [Test]
    public void Revise_WithVersionedDocument_WhenVersionChanged_ThrowsRevisionExceptionAndKeepsVersion()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("changed") };
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new RevisionHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new VersionedDocument { Identifier = 7, Version = 3 };

        Assert.Throws<RevisionException<VersionedDocument, Int32>>(() => handler.Revise(entity, scope.Object));
        Assert.That(entity.Version, Is.EqualTo(3));
    }

    [Test]
    public void Revise_WithVersionedDocument_AtMaximumVersion_ThrowsOverflowExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new RevisionHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new VersionedDocument { Identifier = 7, Version = Int32.MaxValue };

        Assert.Throws<OverflowException>(() => handler.Revise(entity, scope.Object));
        Assert.That(table.PutItems, Is.Empty);
    }

    [Test]
    public void Revise_WithNonNumericVersion_ThrowsInvalidOperationException()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<TextVersionedDocument>(_ => new Document());
        var handler = new RevisionHandler<TextVersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entity = new TextVersionedDocument { Identifier = 7 };

        Assert.Throws<InvalidOperationException>(() => handler.Revise(entity, scope.Object));
        Assert.That(table.PutItems, Is.Empty);
    }

    [Test]
    public void Revise_WithNullMapping_ThrowsInvalidOperationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableRecord>(_ => new Document());
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableRecord>(AutoMoment, new Mock<IMapper>().Object);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<InvalidOperationException>(() => handler.Revise(entity, scope.Object));
        Assert.That(table.PutItems, Is.Empty);
    }

    [Test]
    public async Task Revise_Batch_Async_WritesOneConditionalTransaction()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };
        using var cancellation = new CancellationTokenSource();

        var revised = await handler.Revise(entities, scope.Object, cancellation.Token);

        Assert.That(revised, Is.EqualTo(entities));
        Assert.That(entities.Select(t => t.RevisionMoment), Has.All.Not.EqualTo(default(DateTimeOffset)));
        Assert.That(table.PutItems, Is.Empty);
        Assert.That(table.TransactWrites, Has.Count.EqualTo(1));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.Item["Identifier"].N), Is.EqualTo(new[] { "1", "2" }));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.ConditionExpression), Has.All.EqualTo("attribute_exists(#key)"));
        Assert.That(table.Tokens, Is.EqualTo(new[] { cancellation.Token }));
    }

    [Test]
    public void Revise_Batch_WritesOneConditionalTransaction()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        var revised = handler.Revise(entities, scope.Object);

        Assert.That(revised, Is.EqualTo(entities));
        Assert.That(table.TransactWrites, Has.Count.EqualTo(1));
        Assert.That(table.TransactWrites[0].TransactItems, Has.Count.EqualTo(2));
    }

    [Test]
    public void Revise_Batch_WhenItemDoesNotExist_ThrowsRevisionExceptionWithItsIdentifier()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => Canceled("None", "ConditionalCheckFailed") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 2 } };

        var exception = Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entities, scope.Object));

        Assert.That(exception.Message, Does.Contain("'2'"));
    }

    [Test]
    public void Revise_Batch_WhenCanceledForAnotherReason_PropagatesException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => Canceled("None", "TransactionConflict") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 2 } };

        Assert.Throws<TransactionCanceledException>(() => handler.Revise(entities, scope.Object));
    }

    [Test]
    public void Revise_Batch_WithRepeatedKey_ThrowsRevisionExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 1 } };

        var exception = Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entities, scope.Object));

        Assert.That(exception.InnerException?.Message, Does.Contain("more than once"));
        Assert.That(table.TransactWrites, Is.Empty);
    }

    [Test]
    public void Revise_Batch_WithNullMapping_ThrowsInvalidOperationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableRecord>(_ => new Document());
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableRecord>(AutoMoment, new Mock<IMapper>().Object);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 } };

        Assert.Throws<InvalidOperationException>(() => handler.Revise(entities, scope.Object));
        Assert.That(table.TransactWrites, Is.Empty);
    }

    [Test]
    public void Revise_Batch_WithNoEntities_WritesNothing()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoment);

        var revised = handler.Revise([], scope.Object);

        Assert.That(revised, Is.Empty);
    }

    [Test]
    public void Revise_Batch_WithVersionedDocuments_IncrementsVersionsOfWrittenTransactionsOnly()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = t => t == 2 ? Canceled("ConditionalCheckFailed") : null };
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new RevisionHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoment);
        var entities = Enumerable.Range(1, 101).Select(t => new VersionedDocument { Identifier = t, Version = 1 }).ToList();

        var exception = Assert.Throws<RevisionException<VersionedDocument, Int32>>(() => handler.Revise(entities, scope.Object));

        Assert.That(exception.Message, Does.Contain("'101'"));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.ExpressionAttributeValues[":version"].N), Has.All.EqualTo("1"));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.Item["Revision"].N), Has.All.EqualTo("2"));
        Assert.That(entities.Take(100).Select(t => t.Version), Has.All.EqualTo(2));
        Assert.That(entities[100].Version, Is.EqualTo(1));
    }

    private static TransactionCanceledException Canceled(params String[] codes)
    {
        return new TransactionCanceledException("canceled") { CancellationReasons = codes.Select(t => new CancellationReason { Code = t }).ToList() };
    }

    private static DynamoDBEntry Convert<TValue>(TValue value)
    {
        return DynamoDBEntryConversion.V1.ConvertToEntry(value);
    }

    private static Document ToDocument(SurLaTableDocument document)
    {
        return new Document { ["Identifier"] = Convert(document.Identifier), ["Name"] = Convert(document.Name) };
    }

    private static Document ToDocument(VersionedDocument document)
    {
        var item = new Document { ["Identifier"] = Convert(document.Identifier) };
        if (document.Version is not null)
            item["Revision"] = Convert(document.Version.Value);

        return item;
    }

    public class SurLaTableDocument : IDomainEntity<Int32>, IRevisionMoment
    {
        public Int32 Identifier { get; set; }

        public String Name { get; set; } = String.Empty;

        public DateTimeOffset RevisionMoment { get; set; }
    }

    public class SurLaTableRecord
    {
        public Int32 Identifier { get; set; }
    }

    public class TextVersionedDocument : IDomainEntity<Int32>, IRevisionMoment
    {
        public Int32 Identifier { get; set; }

        public DateTimeOffset RevisionMoment { get; set; }

        [DynamoDBVersion]
        public String? Version { get; set; }
    }

    public class VersionedDocument : IDomainEntity<Int32>, IRevisionMoment
    {
        public Int32 Identifier { get; set; }

        public DateTimeOffset RevisionMoment { get; set; }

        [DynamoDBVersion(AttributeName = "Revision")]
        public Int32? Version { get; set; }
    }
}
