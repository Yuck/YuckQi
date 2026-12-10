using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.MongoDb.Attributes;
using YuckQi.Data.DocumentDb.MongoDb.Exceptions;
using YuckQi.Data.DocumentDb.MongoDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests.Handlers.Write;

public class PhysicalDeletionHandlerTests
{
    [Test]
    public async Task Delete_WithUnacknowledgedWrite_ReturnsEntity()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1 };

        collection.Setup(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>())).Returns(DeleteResult.Unacknowledged.Instance);
        collection.Setup(t => t.DeleteOneAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(DeleteResult.Unacknowledged.Instance);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Delete(entity, scope.Object), Is.SameAs(entity));
            Assert.That(await handler.Delete(entity, scope.Object, CancellationToken.None), Is.SameAs(entity));
        }
    }

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableDocument>(new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Delete_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(() => handler.Delete(entity, null));
    }

    [Test]
    public void Delete_WithScope_ReturnsEntity()
    {
        var scope = CreateMockScope(deletedCount: 1);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        var result = handler.Delete(entity, scope.Object);

        Assert.That(result.Identifier, Is.EqualTo(1));
    }

    [Test]
    public async Task Delete_Async_ReturnsEntity()
    {
        var scope = CreateMockScope(deletedCount: 1, async: true);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        var result = await handler.Delete(entity, scope.Object, CancellationToken.None);

        Assert.That(result.Identifier, Is.EqualTo(1));
    }

    [Test]
    public void Delete_WhenNotFound_ThrowsException()
    {
        var scope = CreateMockScope(deletedCount: 0);
        var handler = new PhysicalDeletionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<PhysicalDeletionException<SurLaTableDocument, Int32>>(() => handler.Delete(entity, scope.Object));
    }

    [Test]
    public void Delete_WithMapper_FiltersByMappedDocumentIdentifier()
    {
        var collection = CreateMockCollection<SurLaTableMappedDocument>(deletedCount: 1);
        var scope = CreateMockScope(collection);
        var mapper = new Mock<IMapper>();
        var filters = new List<FilterDefinition<SurLaTableMappedDocument>>();
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(mapper.Object);
        var entity = new SurLaTable { Identifier = 7 };

        mapper.Setup(t => t.Map<SurLaTableMappedDocument>(entity)).Returns(new SurLaTableMappedDocument { Id = 7, Name = "ABC" });
        collection.Setup(t => t.DeleteOne(scope.Object, Capture.In(filters), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>())).Returns(CreateDeleteResult(1));

        handler.Delete(entity, scope.Object);

        Assert.That(RenderFilter(filters.Single()), Is.EqualTo(new BsonDocument("_id", 7)));
    }

    [Test]
    public void Delete_WithMapperReturningNull_ThrowsDocumentMappingExceptionWithoutDeleting()
    {
        var collection = CreateMockCollection<SurLaTableMappedDocument>(deletedCount: 1);
        var scope = CreateMockScope(collection);
        var mapper = new Mock<IMapper>();
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(mapper.Object);

        Assert.Throws<DocumentMappingException<SurLaTable, SurLaTableMappedDocument>>(() => handler.Delete(new SurLaTable { Identifier = 7 }, scope.Object));

        collection.Verify(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Delete_Async_WithMapperReturningNull_ThrowsDocumentMappingExceptionWithoutDeleting()
    {
        var collection = CreateMockCollection<SurLaTableMappedDocument>(deletedCount: 1);
        var scope = CreateMockScope(collection);
        var mapper = new Mock<IMapper>();
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(mapper.Object);

        await Assert.ThrowsAsync<DocumentMappingException<SurLaTable, SurLaTableMappedDocument>>(async () => await handler.Delete(new SurLaTable { Identifier = 7 }, scope.Object, CancellationToken.None));

        collection.Verify(t => t.DeleteOneAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Delete_WithMapperDroppingIdentifier_ThrowsDocumentMappingExceptionWithoutDeleting()
    {
        var collection = CreateMockCollection<SurLaTableMappedDocument>(deletedCount: 1);
        var scope = CreateMockScope(collection);
        var mapper = new Mock<IMapper>();
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(mapper.Object);

        mapper.Setup(t => t.Map<SurLaTableMappedDocument>(It.IsAny<Object>())).Returns(new SurLaTableMappedDocument { Name = "ABC" });

        Assert.Throws<DocumentMappingException<SurLaTable, SurLaTableMappedDocument>>(() => handler.Delete(new SurLaTable { Identifier = 7 }, scope.Object));

        collection.Verify(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Delete_WithoutMapperForOtherDocumentType_ThrowsInvalidOperationExceptionWithoutDeleting()
    {
        var collection = CreateMockCollection<SurLaTableMappedDocument>(deletedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>();

        Assert.Throws<InvalidOperationException>(() => handler.Delete(new SurLaTable { Identifier = 7 }, scope.Object));

        collection.Verify(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<IMongoCollection<TDocument>> CreateMockCollection<TDocument>(Int64 deletedCount)
    {
        var deleteResult = CreateDeleteResult(deletedCount);
        var collection = new Mock<IMongoCollection<TDocument>>();

        collection.Setup(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<TDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>())).Returns(deleteResult);
        collection.Setup(t => t.DeleteOneAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<TDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(deleteResult);

        return collection;
    }

    private static DeleteResult CreateDeleteResult(Int64 deletedCount)
    {
        var deleteResult = new Mock<DeleteResult>();

        deleteResult.Setup(t => t.DeletedCount).Returns(deletedCount);
        deleteResult.Setup(t => t.IsAcknowledged).Returns(true);

        return deleteResult.Object;
    }

    private static Mock<IClientSessionHandle> CreateMockScope(Int64 deletedCount, Boolean async = false)
    {
        return CreateMockScope(CreateMockCollection<SurLaTableDocument>(deletedCount));
    }

    private static Mock<IClientSessionHandle> CreateMockScope<TDocument>(Mock<IMongoCollection<TDocument>> collection)
    {
        var database = new Mock<IMongoDatabase>();
        database.Setup(t => t.GetCollection<TDocument>(It.IsAny<String>(), It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);

        var client = new Mock<IMongoClient>();
        client.Setup(t => t.GetDatabase(It.IsAny<String>(), It.IsAny<MongoDatabaseSettings>())).Returns(database.Object);

        var scope = new Mock<IClientSessionHandle>();
        scope.Setup(t => t.Client).Returns(client.Object);

        return scope;
    }

    private static BsonDocument RenderFilter<TDocument>(FilterDefinition<TDocument> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;

        return filter.Render(new RenderArgs<TDocument>(registry.GetSerializer<TDocument>(), registry));
    }

    public class SurLaTable : IDomainEntity<Int32>
    {
        public Int32 Identifier { get; set; }
    }

    [Database("TestDb")]
    [Collection("TestCollection")]
    public class SurLaTableDocument : IDomainEntity<Int32>
    {
        [BsonId] public Int32 Identifier { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Database("TestDb")]
    [Collection("TestCollection")]
    public class SurLaTableMappedDocument
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
