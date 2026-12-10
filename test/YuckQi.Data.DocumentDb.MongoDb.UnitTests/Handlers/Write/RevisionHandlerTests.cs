using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.MongoDb.Attributes;
using YuckQi.Data.DocumentDb.MongoDb.Exceptions;
using YuckQi.Data.DocumentDb.MongoDb.Handlers.Write;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests.Handlers.Write;

public class RevisionHandlerTests
{
    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void OptionsConstructor_CreatesInstance()
    {
        var options = new RevisionOptions();
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableDocument>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Revise_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(() => handler.Revise(entity, null));
    }

    [Test]
    public void Revise_Batch_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentNullException>(() => handler.Revise(entities, null));
    }

    [Test]
    public void Revise_WithScope_ReturnsEntity()
    {
        var scope = CreateMockScope(modifiedCount: 1, matchedCount: 1);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "Updated" };

        var result = handler.Revise(entity, scope.Object);

        Assert.That(result.Identifier, Is.EqualTo(1));
    }

    [Test]
    public async Task Revise_Async_ReturnsEntity()
    {
        var scope = CreateMockScope(modifiedCount: 1, matchedCount: 1);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "Updated" };

        var result = await handler.Revise(entity, scope.Object, CancellationToken.None);

        Assert.That(result.Identifier, Is.EqualTo(1));
    }

    [Test]
    public void Revise_WhenMatchedButNotModified_ReturnsEntity()
    {
        var scope = CreateMockScope(modifiedCount: 0, matchedCount: 1);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "Same" };

        var result = handler.Revise(entity, scope.Object);

        Assert.That(result.Identifier, Is.EqualTo(1));
    }

    [Test]
    public void Revise_WhenNotFound_ThrowsException()
    {
        var scope = CreateMockScope(modifiedCount: 0, matchedCount: 0);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entity, scope.Object));
    }

    [Test]
    public void Revise_Batch_ReturnsEntities()
    {
        var scope = CreateMockScope(modifiedCount: 1, matchedCount: 1);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        var result = handler.Revise(entities, scope.Object).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Revise_Batch_Async_ReturnsEntities()
    {
        var scope = CreateMockScope(modifiedCount: 1, matchedCount: 1);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        var result = (await handler.Revise(entities, scope.Object, CancellationToken.None)).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void Revise_WithAutoRevisionMoment_SetsRevisionMoment()
    {
        var scope = CreateMockScope(modifiedCount: 1, matchedCount: 1);
        var options = new RevisionOptions(PropertyHandling.Auto);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        var result = handler.Revise(entity, scope.Object);

        Assert.That(result.RevisionMoment, Is.GreaterThan(DateTimeOffset.UnixEpoch));
    }

    [Test]
    public void Revise_Batch_SendsOneBulkWrite()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        handler.Revise(entities, scope.Object);

        using (Assert.EnterMultipleScope())
        {
            collection.Verify(t => t.BulkWrite(scope.Object, It.Is<IEnumerable<WriteModel<SurLaTableDocument>>>(r => r.Count() == 2), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()), Times.Once);
            collection.Verify(t => t.ReplaceOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<SurLaTableDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Revise_Batch_WithMissingDocument_ThrowsRevisionExceptionForMissingIdentifier()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        collection.Setup(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>())).Returns(CreateBulkWriteResult(2, 1));
        collection.SetupSequence(t => t.CountDocuments(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<CountOptions>(), It.IsAny<CancellationToken>())).Returns(1).Returns(0);

        var exception = Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entities, scope.Object));

        Assert.That(exception.Message, Does.Contain("'2'"));
    }

    [Test]
    public async Task Revise_Batch_Async_WithMissingDocument_ThrowsRevisionExceptionForMissingIdentifier()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        collection.Setup(t => t.BulkWriteAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(CreateBulkWriteResult(2, 1));
        collection.SetupSequence(t => t.CountDocumentsAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<CountOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(0).ReturnsAsync(1);

        var exception = await Assert.ThrowsAsync<RevisionException<SurLaTableDocument, Int32>>(async () => await handler.Revise(entities, scope.Object, CancellationToken.None));

        Assert.That(exception?.Message, Does.Contain("'1'"));
    }

    [Test]
    public void Revise_Batch_WhenEveryDocumentExistsAfterIncompleteMatch_ThrowsRevisionException()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        collection.Setup(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>())).Returns(CreateBulkWriteResult(2, 1));
        collection.Setup(t => t.CountDocuments(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<CountOptions>(), It.IsAny<CancellationToken>())).Returns(1);

        var exception = Assert.Throws<RevisionException<SurLaTableDocument, Int32>>(() => handler.Revise(entities, scope.Object));

        Assert.That(exception.InnerException, Is.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public void Revise_Batch_WithNoEntities_DoesNotWrite()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();

        var result = handler.Revise([], scope.Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Empty);
            collection.Verify(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public async Task Revise_WithUnacknowledgedWrite_ReturnsEntity()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        collection.Setup(t => t.ReplaceOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<SurLaTableDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>())).Returns(ReplaceOneResult.Unacknowledged.Instance);
        collection.Setup(t => t.ReplaceOneAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<SurLaTableDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(ReplaceOneResult.Unacknowledged.Instance);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Revise(entity, scope.Object), Is.SameAs(entity));
            Assert.That(await handler.Revise(entity, scope.Object, CancellationToken.None), Is.SameAs(entity));
        }
    }

    [Test]
    public void Revise_Batch_WithUnacknowledgedWrite_ReturnsEntitiesWithoutCheckingExistence()
    {
        var collection = CreateMockCollection(modifiedCount: 1, matchedCount: 1);
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        collection.Setup(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>())).Returns(new BulkWriteResult<SurLaTableDocument>.Unacknowledged(2, []));

        var result = handler.Revise(entities, scope.Object).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Has.Count.EqualTo(2));
            collection.Verify(t => t.CountDocuments(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<CountOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Revise_WithMapperDroppingIdentifier_ThrowsDocumentMappingExceptionWithoutWriting()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var mapper = new Mock<IMapper>();
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, mapper.Object);

        mapper.Setup(t => t.Map<SurLaTableMappedDocument>(It.IsAny<Object>())).Returns(new SurLaTableMappedDocument { Name = "ABC" });

        Assert.Throws<DocumentMappingException<SurLaTableDocument, SurLaTableMappedDocument>>(() => handler.Revise(new SurLaTableDocument { Identifier = 1, Name = "ABC" }, scope.Object));

        collection.Verify(t => t.ReplaceOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<SurLaTableMappedDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Revise_Batch_WithMapperDroppingIdentifier_ThrowsDocumentMappingExceptionWithoutWriting()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var mapper = new Mock<IMapper>();
        var scope = CreateMockScope(collection);
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, mapper.Object);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" }, new SurLaTableDocument { Identifier = 2, Name = "DEF" } };

        mapper.Setup(t => t.Map<IReadOnlyCollection<SurLaTableMappedDocument>>(It.IsAny<Object>())).Returns(new List<SurLaTableMappedDocument> { new () { Id = 1 }, new () { Id = 0 } });

        Assert.Throws<DocumentMappingException<SurLaTableDocument, SurLaTableMappedDocument>>(() => handler.Revise(entities, scope.Object));

        collection.Verify(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableMappedDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Revise_Batch_WithMapperReturningFewerDocuments_ThrowsDocumentMappingExceptionWithoutWriting()
    {
        var mapper = new Mock<IMapper>();
        var database = new Mock<IMongoDatabase>();
        var client = new Mock<IMongoClient>();
        var scope = new Mock<IClientSessionHandle>();
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var handler = new RevisionHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, mapper.Object);
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        mapper.Setup(t => t.Map<IReadOnlyCollection<SurLaTableMappedDocument>>(It.IsAny<Object>())).Returns(new List<SurLaTableMappedDocument>());
        database.Setup(t => t.GetCollection<SurLaTableMappedDocument>(It.IsAny<String>(), It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
        client.Setup(t => t.GetDatabase(It.IsAny<String>(), It.IsAny<MongoDatabaseSettings>())).Returns(database.Object);
        scope.Setup(t => t.Client).Returns(client.Object);

        Assert.Throws<DocumentMappingException<SurLaTableDocument, SurLaTableMappedDocument>>(() => handler.Revise(entities, scope.Object));

        collection.Verify(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableMappedDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static BulkWriteResult<SurLaTableDocument> CreateBulkWriteResult(Int32 requestCount, Int64 matchedCount)
    {
        return new BulkWriteResult<SurLaTableDocument>.Acknowledged(requestCount, matchedCount, 0, 0, matchedCount, [], []);
    }

    private static Mock<IMongoCollection<SurLaTableDocument>> CreateMockCollection(Int64 modifiedCount, Int64 matchedCount)
    {
        var replaceResult = new Mock<ReplaceOneResult>();
        replaceResult.Setup(t => t.ModifiedCount).Returns(modifiedCount);
        replaceResult.Setup(t => t.MatchedCount).Returns(matchedCount);
        replaceResult.Setup(t => t.IsAcknowledged).Returns(true);

        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        collection.Setup(t => t.ReplaceOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<SurLaTableDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>())).Returns(replaceResult.Object);
        collection.Setup(t => t.ReplaceOneAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<SurLaTableDocument>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync(replaceResult.Object);
        collection.Setup(t => t.BulkWrite(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()))
                  .Returns((IClientSessionHandle _, IEnumerable<WriteModel<SurLaTableDocument>> requests, BulkWriteOptions _, CancellationToken _) => CreateBulkWriteResult(requests.Count(), requests.Count() * matchedCount));
        collection.Setup(t => t.BulkWriteAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<WriteModel<SurLaTableDocument>>>(), It.IsAny<BulkWriteOptions>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync((IClientSessionHandle _, IEnumerable<WriteModel<SurLaTableDocument>> requests, BulkWriteOptions _, CancellationToken _) => CreateBulkWriteResult(requests.Count(), requests.Count() * matchedCount));

        return collection;
    }

    private static Mock<IClientSessionHandle> CreateMockScope(Int64 modifiedCount, Int64 matchedCount)
    {
        return CreateMockScope(CreateMockCollection(modifiedCount, matchedCount));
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

    [Database("TestDb")]
    [Collection("TestCollection")]
    public class SurLaTableDocument : IDomainEntity<Int32>, IRevisionMoment
    {
        [BsonId] public Int32 Identifier { get; set; }

        public String Name { get; set; } = String.Empty;

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    [Database("TestDb")]
    [Collection("TestCollection")]
    public class SurLaTableMappedDocument
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
