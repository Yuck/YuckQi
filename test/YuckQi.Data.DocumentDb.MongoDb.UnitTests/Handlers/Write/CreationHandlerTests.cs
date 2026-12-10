using System.Net;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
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

public class CreationHandlerTests
{
    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void OptionsConstructor_CreatesInstance()
    {
        var options = new CreationOptions<Int32>();
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle, SurLaTableDocument>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Create_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(() => handler.Create(entity, null));
    }

    [Test]
    public void Create_Batch_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entities = new[] { new SurLaTableDocument { Identifier = 1, Name = "ABC" } };

        Assert.Throws<ArgumentNullException>(() => handler.Create(entities, null));
    }

    [Test]
    public void Create_WithOtherIdentifierType_ThrowsBeforeInserting()
    {
        var scope = new Mock<IClientSessionHandle>();
        var handler = new CreationHandler<WideEntity, Int64, IClientSessionHandle, SurLaTableDocument>(null, new Mock<IMapper>().Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<InvalidOperationException>(() => handler.Create(new WideEntity { Identifier = 1 }, scope.Object));
            Assert.Throws<InvalidOperationException>(() => handler.Create([new WideEntity { Identifier = 1 }], scope.Object));
            scope.VerifyNoOtherCalls();
        }
    }

    [Test]
    public void Create_WithScope_ReturnsEntity()
    {
        var scope = CreateMockScope();
        var options = new CreationOptions<Int32>(identifierFactory: () => 42);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entity = new SurLaTableDocument { Name = "ABC" };

        var result = handler.Create(entity, scope.Object);

        Assert.That(result.Identifier, Is.EqualTo(42));
    }

    [Test]
    public async Task Create_Async_ReturnsEntity()
    {
        var scope = CreateMockScope();
        var options = new CreationOptions<Int32>(identifierFactory: () => 42);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entity = new SurLaTableDocument { Name = "ABC" };

        var result = await handler.Create(entity, scope.Object, CancellationToken.None);

        Assert.That(result.Identifier, Is.EqualTo(42));
    }

    [Test]
    public void Create_Batch_ReturnsEntities()
    {
        var scope = CreateMockScope();
        var counter = 0;
        var options = new CreationOptions<Int32>(identifierFactory: () => ++counter);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entities = new[] { new SurLaTableDocument { Name = "ABC" }, new SurLaTableDocument { Name = "DEF" } };

        var result = handler.Create(entities, scope.Object).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Create_Batch_Async_ReturnsEntities()
    {
        var scope = CreateMockScope();
        var counter = 0;
        var options = new CreationOptions<Int32>(identifierFactory: () => ++counter);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entities = new[] { new SurLaTableDocument { Name = "ABC" }, new SurLaTableDocument { Name = "DEF" } };

        var result = (await handler.Create(entities, scope.Object, CancellationToken.None)).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void Create_WithUnsetIdentifier_DeletesInsertedDocumentAndThrowsCreationException()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Name = "ABC" };

        Assert.Throws<CreationException<SurLaTableDocument>>(() => handler.Create(entity, scope.Object));

        collection.Verify(t => t.DeleteOne(scope.Object, It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Create_Async_WithUnsetIdentifier_DeletesInsertedDocumentAndThrowsCreationException()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();
        var entity = new SurLaTableDocument { Name = "ABC" };

        await Assert.ThrowsAsync<CreationException<SurLaTableDocument>>(async () => await handler.Create(entity, scope.Object, CancellationToken.None));

        collection.Verify(t => t.DeleteOneAsync(scope.Object, It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Create_WithZeroIdentifierAndAllowDefaultIdentifier_KeepsInsertedDocument()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(new CreationOptions<Int32>(allowDefaultIdentifier: true));
        var entity = new SurLaTableDocument { Identifier = 0, Name = "Unknown" };

        var result = handler.Create(entity, scope.Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier, Is.Zero);
            collection.Verify(t => t.DeleteOne(It.IsAny<IClientSessionHandle>(), It.IsAny<FilterDefinition<SurLaTableDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Create_WithAutoCreationMoment_SetsCreationMoment()
    {
        var scope = CreateMockScope();
        var options = new CreationOptions<Int32>(identifierFactory: () => 1, creationMomentAssignment: PropertyHandling.Auto);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(options);
        var entity = new SurLaTableDocument { Name = "ABC" };

        var result = handler.Create(entity, scope.Object);

        Assert.That(result.CreationMoment, Is.GreaterThan(DateTimeOffset.UnixEpoch));
    }

    [Test]
    public void Create_Batch_WithUnsetCreationMoment_ThrowsArgumentExceptionWithoutInserting()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var counter = 0;
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(new CreationOptions<Int32>(identifierFactory: () => ++counter));
        var entities = new[] { new SurLaTableDocument { Name = "ABC" }, new SurLaTableDocument { Name = "DEF", CreationMoment = default } };

        Assert.Throws<ArgumentException>(() => handler.Create(entities, scope.Object));

        collection.Verify(t => t.InsertMany(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<SurLaTableDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Create_Batch_WithMapper_SetsGeneratedIdentifiersOnEntities()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(2).Object);
        var entities = new[] { new SurLaTable(), new SurLaTable() };

        collection.Setup(t => t.InsertMany(scope.Object, It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()))
                  .Callback<IClientSessionHandle, IEnumerable<SurLaTableMappedDocument>, InsertManyOptions, CancellationToken>((_, documents, _, _) => GenerateIdentifiers(documents));

        var result = handler.Create(entities, scope.Object).Select(t => t.Identifier);

        Assert.That(result, Is.EqualTo(new[] { 10, 11 }));
    }

    [Test]
    public async Task Create_Batch_Async_WithMapper_SetsGeneratedIdentifiersOnEntities()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(2).Object);
        var entities = new[] { new SurLaTable(), new SurLaTable() };

        collection.Setup(t => t.InsertManyAsync(scope.Object, It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()))
                  .Callback<IClientSessionHandle, IEnumerable<SurLaTableMappedDocument>, InsertManyOptions, CancellationToken>((_, documents, _, _) => GenerateIdentifiers(documents))
                  .Returns(Task.CompletedTask);

        var result = (await handler.Create(entities, scope.Object, CancellationToken.None)).Select(t => t.Identifier);

        Assert.That(result, Is.EqualTo(new[] { 10, 11 }));
    }

    [Test]
    public void Create_Batch_WithUnsetIdentifier_DeletesEveryInsertedDocumentAndThrowsCreationException()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var filters = new List<FilterDefinition<SurLaTableMappedDocument>>();
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(2).Object);

        collection.Setup(t => t.InsertMany(scope.Object, It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()))
                  .Callback<IClientSessionHandle, IEnumerable<SurLaTableMappedDocument>, InsertManyOptions, CancellationToken>((_, documents, _, _) => documents.First().Id = 10);
        collection.Setup(t => t.DeleteMany(scope.Object, Capture.In(filters), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()));

        Assert.Throws<CreationException<SurLaTable>>(() => handler.Create([new SurLaTable(), new SurLaTable()], scope.Object));
        Assert.That(RenderFilter(filters.Single()), Is.EqualTo(new BsonDocument("_id", new BsonDocument("$in", new BsonArray { 10, 0 }))));
    }

    [Test]
    public async Task Create_Batch_Async_WithUnsetIdentifier_DeletesEveryInsertedDocumentAndThrowsCreationException()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(1).Object);

        await Assert.ThrowsAsync<CreationException<SurLaTable>>(async () => await handler.Create([new SurLaTable()], scope.Object, CancellationToken.None));

        collection.Verify(t => t.DeleteManyAsync(scope.Object, It.IsAny<FilterDefinition<SurLaTableMappedDocument>>(), It.IsAny<DeleteOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Create_Batch_WithMapperReturningFewerDocuments_ThrowsDocumentMappingExceptionWithoutInserting()
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(1).Object);

        Assert.Throws<DocumentMappingException<SurLaTable, SurLaTableMappedDocument>>(() => handler.Create([new SurLaTable(), new SurLaTable()], scope.Object));

        collection.Verify(t => t.InsertMany(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Create_Batch_WithNoEntities_DoesNotInsert()
    {
        var collection = new Mock<IMongoCollection<SurLaTableDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>();

        var result = handler.Create([], scope.Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Empty);
            collection.Verify(t => t.InsertMany(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<SurLaTableDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Create_WithDatabaseName_UsesItInsteadOfAttribute()
    {
        var scope = CreateMockScope();
        var client = Mock.Get(scope.Object.Client);
        var handler = new CreationHandler<SurLaTableDocument, Int32, IClientSessionHandle>(databaseName: "Staging");

        handler.Create(new SurLaTableDocument { Identifier = 1 }, scope.Object);

        client.Verify(t => t.GetDatabase("Staging", It.IsAny<MongoDatabaseSettings>()), Times.Once);
    }

    [TestCase(false, 10, 11)]
    [TestCase(true, 0, 0)]
    public async Task Create_Batch_WhenInsertFails_SetsIdentifiersOfInsertedDocumentsOutsideTransaction(Boolean isInTransaction, Int32 first, Int32 second)
    {
        var collection = new Mock<IMongoCollection<SurLaTableMappedDocument>>();
        var scope = CreateMockScope(collection);
        var handler = new CreationHandler<SurLaTable, Int32, IClientSessionHandle, SurLaTableMappedDocument>(null, CreateMockMapper(3).Object);
        var entities = new[] { new SurLaTable(), new SurLaTable(), new SurLaTable() };
        var asyncEntities = new[] { new SurLaTable(), new SurLaTable(), new SurLaTable() };

        scope.Setup(t => t.IsInTransaction).Returns(isInTransaction);
        collection.Setup(t => t.InsertMany(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()))
                  .Callback((IClientSessionHandle _, IEnumerable<SurLaTableMappedDocument> documents, InsertManyOptions _, CancellationToken _) => GenerateIdentifiers(documents))
                  .Throws(CreateBulkWriteException(3, 2));
        collection.Setup(t => t.InsertManyAsync(It.IsAny<IClientSessionHandle>(), It.IsAny<IEnumerable<SurLaTableMappedDocument>>(), It.IsAny<InsertManyOptions>(), It.IsAny<CancellationToken>()))
                  .Callback((IClientSessionHandle _, IEnumerable<SurLaTableMappedDocument> documents, InsertManyOptions _, CancellationToken _) => GenerateIdentifiers(documents))
                  .ThrowsAsync(CreateBulkWriteException(3, 2));

        Assert.Throws<MongoBulkWriteException<SurLaTableMappedDocument>>(() => handler.Create(entities, scope.Object));
        await Assert.ThrowsAsync<MongoBulkWriteException<SurLaTableMappedDocument>>(() => handler.Create(asyncEntities, scope.Object, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Select(t => t.Identifier), Is.EqualTo(new[] { first, second, 0 }));
            Assert.That(asyncEntities.Select(t => t.Identifier), Is.EqualTo(new[] { first, second, 0 }));
        }
    }

    private static MongoBulkWriteException<SurLaTableMappedDocument> CreateBulkWriteException(Int32 requestCount, Int64 insertedCount)
    {
        var connection = new ConnectionId(new ServerId(new ClusterId(), new DnsEndPoint("localhost", 27017)));
        var result = new BulkWriteResult<SurLaTableMappedDocument>.Acknowledged(requestCount, 0, 0, insertedCount, 0, [], []);

        return new MongoBulkWriteException<SurLaTableMappedDocument>(connection, result, [], null, []);
    }

    private static Mock<IMapper> CreateMockMapper(Int32 documentCount)
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<IReadOnlyCollection<SurLaTableMappedDocument>>(It.IsAny<Object>())).Returns(() => Enumerable.Range(0, documentCount).Select(_ => new SurLaTableMappedDocument()).ToList());

        return mapper;
    }

    private static Mock<IClientSessionHandle> CreateMockScope()
    {
        return CreateMockScope(new Mock<IMongoCollection<SurLaTableDocument>>());
    }

    private static Mock<IClientSessionHandle> CreateMockScope<TDocument>(Mock<IMongoCollection<TDocument>> collection)
    {
        var database = new Mock<IMongoDatabase>();
        var client = new Mock<IMongoClient>();
        var scope = new Mock<IClientSessionHandle>();

        database.Setup(t => t.GetCollection<TDocument>(It.IsAny<String>(), It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
        client.Setup(t => t.GetDatabase(It.IsAny<String>(), It.IsAny<MongoDatabaseSettings>())).Returns(database.Object);
        scope.Setup(t => t.Client).Returns(client.Object);

        return scope;
    }

    private static void GenerateIdentifiers(IEnumerable<SurLaTableMappedDocument> documents)
    {
        var identifier = 10;

        foreach (var document in documents)
            document.Id = identifier++;
    }

    private static BsonDocument RenderFilter<TDocument>(FilterDefinition<TDocument> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;

        return filter.Render(new RenderArgs<TDocument>(registry.GetSerializer<TDocument>(), registry));
    }

    public class SurLaTable : IDomainEntity<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public Int32 Identifier { get; set; }
    }

    [Database("TestDb")]
    [Collection("TestCollection")]
    public class SurLaTableDocument : IDomainEntity<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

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

    public class WideEntity : IDomainEntity<Int64>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public Int64 Identifier { get; set; }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Create_WithIdentifierLeftOutOfDocument_ThrowsCreationExceptionWithoutInserting(Boolean allowDefaultIdentifier)
    {
        var collection = new Mock<IMongoCollection<OmittingDocument>>(MockBehavior.Strict);
        var scope = CreateMockScope(collection);
        var options = new CreationOptions<Int32>(allowDefaultIdentifier: allowDefaultIdentifier);
        var handler = new CreationHandler<OmittingDocument, Int32, IClientSessionHandle>(options);

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<CreationException<OmittingDocument>>(() => handler.Create(new OmittingDocument(), scope.Object));
            Assert.Throws<CreationException<OmittingDocument>>(() => handler.Create([new OmittingDocument { Identifier = 1 }, new OmittingDocument()], scope.Object));
            await Assert.ThrowsAsync<CreationException<OmittingDocument>>(() => handler.Create(new OmittingDocument(), scope.Object, CancellationToken.None));
            await Assert.ThrowsAsync<CreationException<OmittingDocument>>(() => handler.Create([new OmittingDocument()], scope.Object, CancellationToken.None));
        }
    }

    [Test]
    public void Create_WithIdentifierWrittenOnlyWhenSet_InsertsDocument()
    {
        var collection = new Mock<IMongoCollection<OmittingDocument>>();
        var handler = new CreationHandler<OmittingDocument, Int32, IClientSessionHandle>();

        handler.Create(new OmittingDocument { Identifier = 1 }, CreateMockScope(collection).Object);

        collection.Verify(t => t.InsertOne(It.IsAny<IClientSessionHandle>(), It.IsAny<OmittingDocument>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Database("TestDb")]
    public class OmittingDocument : IDomainEntity<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        [BsonId] [BsonIgnoreIfDefault] public Int32 Identifier { get; set; }
    }
}
