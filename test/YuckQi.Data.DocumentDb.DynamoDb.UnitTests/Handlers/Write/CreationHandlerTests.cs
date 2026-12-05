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

public class CreationHandlerTests
{
    private static readonly CreationOptions<Int32> AutoMoments = new(null, PropertyHandling.Auto, PropertyHandling.Auto);

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void OptionsConstructor_CreatesInstance()
    {
        var options = new CreationOptions<Int32>();
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(options);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Create_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Create(entity, null);
    }

    [Test]
    public void Create_Batch_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Create(entities, null);
    }

    [Test]
    public async Task Create_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Create(entity, null, CancellationToken.None);
    }

    [Test]
    public async Task Create_Batch_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Create(entities, null, CancellationToken.None);
    }

    [Test]
    public void Create_Batch_WithUnsetCreationMoment_ThrowsArgumentExceptionWithoutWriting()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentException>(() => handler.Create(entities, scope.Object));
    }

    [Test]
    public async Task Create_Batch_Async_WithUnsetCreationMoment_ThrowsArgumentExceptionWithoutWriting()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.Create(entities, scope.Object, CancellationToken.None));
    }

    [Test]
    public async Task Create_Async_PutsItemOnlyWhenKeyDoesNotExist()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };
        using var cancellation = new CancellationTokenSource();

        var created = await handler.Create(entity, scope.Object, cancellation.Token);

        Assert.That(created.Identifier, Is.EqualTo(7));
        Assert.That(table.PutItems, Has.Count.EqualTo(1));
        Assert.That(table.PutItems[0].ConditionExpression, Is.EqualTo("attribute_not_exists(#key)"));
        Assert.That(table.PutItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier" }));
        Assert.That(table.PutItems[0].Item["Identifier"].N, Is.EqualTo("7"));
        Assert.That(table.Tokens, Is.EqualTo(new[] { cancellation.Token }));
    }

    [Test]
    public void Create_WhenKeyExists_ThrowsCreationException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("exists") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        var exception = Assert.Throws<CreationException<SurLaTableDocument>>(() => handler.Create(entity, scope.Object));

        Assert.That(exception.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(exception.InnerException?.Message, Does.Contain("'7'"));
    }

    [Test]
    public async Task Create_Async_WhenKeyExists_ThrowsCreationException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("exists") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        await Assert.ThrowsAsync<CreationException<SurLaTableDocument>>(async () => await handler.Create(entity, scope.Object, CancellationToken.None));
    }

    [Test]
    public void Create_WhenWriteFailsOtherwise_PropagatesException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ProvisionedThroughputExceededException("throttled") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<ProvisionedThroughputExceededException>(() => handler.Create(entity, scope.Object));
    }

    [Test]
    public void Create_WithVersionedDocument_InitializesVersion()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new CreationHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new VersionedDocument { Identifier = 7 };

        handler.Create(entity, scope.Object);

        Assert.That(table.PutItems[0].ConditionExpression, Is.EqualTo("attribute_not_exists(#key)"));
        Assert.That(table.PutItems[0].Item["Revision"].N, Is.EqualTo("0"));
        Assert.That(entity.Version, Is.EqualTo(0));
    }

    [Test]
    public void Create_WithVersionedDocument_WhenKeyExists_LeavesVersionUnset()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("exists") };
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new CreationHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entity = new VersionedDocument { Identifier = 7 };

        Assert.Throws<CreationException<VersionedDocument>>(() => handler.Create(entity, scope.Object));
        Assert.That(entity.Version, Is.Null);
    }

    [Test]
    public void Create_WithNullMapping_ThrowsInvalidOperationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableRecord>(_ => new Document());
        var mapper = new Mock<IMapper>();
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableRecord>(AutoMoments, mapper.Object);
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<InvalidOperationException>(() => handler.Create(entity, scope.Object));
        Assert.That(table.PutItems, Is.Empty);
    }

    [Test]
    public async Task Create_Batch_Async_WritesOneConditionalTransaction()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };
        using var cancellation = new CancellationTokenSource();

        var created = await handler.Create(entities, scope.Object, cancellation.Token);

        Assert.That(created, Is.EqualTo(entities));
        Assert.That(table.PutItems, Is.Empty);
        Assert.That(table.TransactWrites, Has.Count.EqualTo(1));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.Item["Identifier"].N), Is.EqualTo(new[] { "1", "2" }));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.ConditionExpression), Has.All.EqualTo("attribute_not_exists(#key)"));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.ExpressionAttributeNames["#key"]), Has.All.EqualTo("Identifier"));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.TableName), Has.All.EqualTo("SurLaTable"));
        Assert.That(table.Tokens, Is.EqualTo(new[] { cancellation.Token }));
    }

    [Test]
    public void Create_Batch_WritesOneConditionalTransaction()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        var created = handler.Create(entities, scope.Object);

        Assert.That(created, Is.EqualTo(entities));
        Assert.That(table.TransactWrites, Has.Count.EqualTo(1));
        Assert.That(table.TransactWrites[0].TransactItems, Has.Count.EqualTo(2));
    }

    [Test]
    public void Create_Batch_AssignsIdentifiersAndMomentsBeforeWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var next = 40;
        var options = new CreationOptions<Int32>(() => ++next, PropertyHandling.Auto, PropertyHandling.Auto);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(options);
        var entities = new[] { new SurLaTableDocument { Name = "ABC" }, new SurLaTableDocument { Name = "DEF" } };

        handler.Create(entities, scope.Object);

        Assert.That(entities.Select(t => t.Identifier), Is.EqualTo(new[] { 41, 42 }));
        Assert.That(entities.Select(t => t.CreationMoment), Has.All.Not.EqualTo(default(DateTimeOffset)));
        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.Item["Identifier"].N), Is.EqualTo(new[] { "41", "42" }));
    }

    [Test]
    public void Create_Batch_WithMoreThanOneHundredEntities_WritesOneTransactionPerHundred()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = Enumerable.Range(1, 150).Select(t => new SurLaTableDocument { Identifier = t }).ToList();

        handler.Create(entities, scope.Object);

        Assert.That(table.TransactWrites.Select(t => t.TransactItems.Count), Is.EqualTo(new[] { 100, 50 }));
    }

    [Test]
    public void Create_Batch_WhenKeyExists_ThrowsCreationExceptionNamingTheEntity()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => Canceled("None", "ConditionalCheckFailed") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 2 } };

        var exception = Assert.Throws<CreationException<SurLaTableDocument>>(() => handler.Create(entities, scope.Object));

        Assert.That(exception.InnerException?.Message, Does.Contain("'2'"));
    }

    [Test]
    public void Create_Batch_WhenKeyExistsInLaterTransaction_ThrowsCreationExceptionNamingTheEntity()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = t => t == 2 ? Canceled([.. Enumerable.Repeat("None", 10), "ConditionalCheckFailed"]) : null };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = Enumerable.Range(1, 150).Select(t => new SurLaTableDocument { Identifier = t }).ToList();

        var exception = Assert.Throws<CreationException<SurLaTableDocument>>(() => handler.Create(entities, scope.Object));

        Assert.That(exception.InnerException?.Message, Does.Contain("'111'"));
        Assert.That(table.TransactWrites, Has.Count.EqualTo(2));
    }

    [Test]
    public void Create_Batch_WhenCanceledForAnotherReason_PropagatesException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => Canceled("TransactionConflict", "None") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 2 } };

        Assert.Throws<TransactionCanceledException>(() => handler.Create(entities, scope.Object));
    }

    [Test]
    public void Create_Batch_WithRepeatedKey_ThrowsCreationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument { Identifier = 2 }, new SurLaTableDocument { Identifier = 1 } };

        var exception = Assert.Throws<CreationException<SurLaTableDocument>>(() => handler.Create(entities, scope.Object));

        Assert.That(exception.InnerException?.Message, Does.Contain("more than once"));
        Assert.That(table.TransactWrites, Is.Empty);
    }

    [Test]
    public void Create_Batch_WithSameHashKeyAndDifferentRangeKeys_WritesEveryItem()
    {
        var table = new TableMock("Identifier", "Name");
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 1, Name = "DEF" } };

        handler.Create(entities, scope.Object);

        Assert.That(table.TransactWrites[0].TransactItems, Has.Count.EqualTo(2));
    }

    [Test]
    public void Create_Batch_WithUnsetIdentifier_ThrowsInvalidOperationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 }, new SurLaTableDocument() };

        Assert.Throws<InvalidOperationException>(() => handler.Create(entities, scope.Object));
        Assert.That(table.TransactWrites, Is.Empty);
    }

    [Test]
    public void Create_Batch_WithNullMapping_ThrowsInvalidOperationExceptionWithoutWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableRecord>(_ => new Document());
        var mapper = new Mock<IMapper>();
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableRecord>(AutoMoments, mapper.Object);
        var entities = new[] { new SurLaTableDocument { Identifier = 1 } };

        Assert.Throws<InvalidOperationException>(() => handler.Create(entities, scope.Object));
        Assert.That(table.TransactWrites, Is.Empty);
    }

    [Test]
    public void Create_Batch_WithNoEntities_WritesNothing()
    {
        var scope = new Mock<IDynamoDBContext>(MockBehavior.Strict);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IDynamoDBContext>(AutoMoments);

        var created = handler.Create([], scope.Object);

        Assert.That(created, Is.Empty);
    }

    [Test]
    public void Create_Batch_WithVersionedDocuments_InitializesVersionsAfterWriting()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new CreationHandler<VersionedDocument, Int32, IDynamoDBContext>(AutoMoments);
        var entities = new[] { new VersionedDocument { Identifier = 1 }, new VersionedDocument { Identifier = 2, Version = 5 } };

        handler.Create(entities, scope.Object);

        Assert.That(table.TransactWrites[0].TransactItems.Select(t => t.Put.Item["Revision"].N), Is.EqualTo(new[] { "0", "5" }));
        Assert.That(entities.Select(t => t.Version), Is.EqualTo(new Int32?[] { 0, 5 }));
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

    public class SurLaTableDocument : IDomainEntity<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; }

        public Int32 Identifier { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class SurLaTableRecord
    {
        public Int32 Identifier { get; set; }
    }

    public class VersionedDocument : IDomainEntity<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; }

        public Int32 Identifier { get; set; }

        [DynamoDBVersion(AttributeName = "Revision")]
        public Int32? Version { get; set; }
    }
}
