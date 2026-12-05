using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Handlers.Write;

public class PhysicalDeletionHandlerTests
{
    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Delete_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Delete(entity, null);
    }

    [Test]
    public async Task Delete_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Delete(entity, null, CancellationToken.None);
    }

    [Test]
    public async Task Delete_Async_DeletesItemOnlyWhenKeyExists()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };
        using var cancellation = new CancellationTokenSource();

        var deleted = await handler.Delete(entity, scope.Object, cancellation.Token);

        Assert.That(deleted, Is.SameAs(entity));
        Assert.That(table.DeleteItems, Has.Count.EqualTo(1));
        Assert.That(table.DeleteItems[0].Key["Identifier"].N, Is.EqualTo("7"));
        Assert.That(table.DeleteItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key)"));
        Assert.That(table.DeleteItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier" }));
        Assert.That(table.Tokens, Is.EqualTo(new[] { cancellation.Token }));
    }

    [Test]
    public void Delete_DeletesItemOnlyWhenKeyExists()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        handler.Delete(entity, scope.Object);

        Assert.That(table.DeleteItems, Has.Count.EqualTo(1));
        Assert.That(table.DeleteItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key)"));
    }

    [Test]
    public void Delete_WhenItemDoesNotExist_ThrowsPhysicalDeletionException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("missing") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<PhysicalDeletionException<SurLaTableDocument, Int32>>(() => handler.Delete(entity, scope.Object));
    }

    [Test]
    public async Task Delete_Async_WhenItemDoesNotExist_ThrowsPhysicalDeletionException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ConditionalCheckFailedException("missing") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        await Assert.ThrowsAsync<PhysicalDeletionException<SurLaTableDocument, Int32>>(async () => await handler.Delete(entity, scope.Object, CancellationToken.None));
    }

    [Test]
    public void Delete_WithVersionedDocument_ChecksVersion()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<VersionedDocument, Int32, IDynamoDBContext>();
        var entity = new VersionedDocument { Identifier = 7, Version = 3 };

        handler.Delete(entity, scope.Object);

        Assert.That(table.DeleteItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key) AND #version = :version"));
        Assert.That(table.DeleteItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier", ["#version"] = "Version" }));
        Assert.That(table.DeleteItems[0].ExpressionAttributeValues[":version"].N, Is.EqualTo("3"));
    }

    [Test]
    public void Delete_WithVersionedDocument_WithoutVersion_ChecksKeyOnly()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateWriteScope<VersionedDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<VersionedDocument, Int32, IDynamoDBContext>();
        var entity = new VersionedDocument { Identifier = 7 };

        handler.Delete(entity, scope.Object);

        Assert.That(table.DeleteItems[0].ConditionExpression, Is.EqualTo("attribute_exists(#key)"));
        Assert.That(table.DeleteItems[0].ExpressionAttributeNames, Is.EqualTo(new Dictionary<String, String> { ["#key"] = "Identifier" }));
    }

    [Test]
    public void Delete_WhenWriteFailsOtherwise_PropagatesException()
    {
        var table = new TableMock("Identifier", null) { WriteFailure = _ => new ProvisionedThroughputExceededException("throttled") };
        var scope = table.CreateWriteScope<SurLaTableDocument>(ToDocument);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var entity = new SurLaTableDocument { Identifier = 7, Name = "ABC" };

        Assert.Throws<ProvisionedThroughputExceededException>(() => handler.Delete(entity, scope.Object));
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
            item["Version"] = Convert(document.Version.Value);

        return item;
    }

    public class SurLaTableDocument : IDomainEntity<Int32>
    {
        public Int32 Identifier { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class VersionedDocument : IDomainEntity<Int32>
    {
        public Int32 Identifier { get; set; }

        [DynamoDBVersion]
        public Int64? Version { get; set; }
    }
}
