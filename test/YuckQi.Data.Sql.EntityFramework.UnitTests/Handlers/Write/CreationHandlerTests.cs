using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sql.EntityFramework.Handlers.Write;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Write;

public class CreationHandlerTests
{
    [Test]
    public async Task Create_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var handler = new CreationHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new Mock<IMapper>().Object);
        var entity = new Customer { Identifier = 1, Name = "Ada" };

        var exception = Assert.Throws<RecordMappingException<Customer, CustomerRecord>>(() => handler.Create(entity, context));
        await Assert.ThrowsAsync<RecordMappingException<Customer, CustomerRecord>>(() => handler.Create(entity, context, CancellationToken.None));

        Assert.That(exception?.Message, Does.Contain(nameof(Customer)).And.Contain(nameof(CustomerRecord)));
    }

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext, SurLaTableRecord>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Create_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC", CreationMoment = DateTimeOffset.UtcNow };

        Assert.Throws<ArgumentNullException>(() => handler.Create(entity, null));
    }

    [Test]
    public async Task CreateAsync_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC", CreationMoment = DateTimeOffset.UtcNow };

        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.Create(entity, null, CancellationToken.None));
    }

    [Test]
    public void Create_WithScope_AddsEntityAndReturnsIdentifier()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Id = 1, Name = "ABC", CreationMoment = DateTimeOffset.UtcNow };

        var result = handler.Create(entity, context);
        context.SaveChanges();

        Assert.That(result.Identifier, Is.EqualTo(1));
        Assert.That(context.ChangeTracker.Entries<SurLaTableRecord>().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task CreateAsync_WithScope_AddsEntityAndReturnsIdentifier()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Id = 1, Name = "XYZ", CreationMoment = DateTimeOffset.UtcNow };

        var result = await handler.Create(entity, context, CancellationToken.None);
        await context.SaveChangesAsync(CancellationToken.None);

        Assert.That(result.Identifier, Is.EqualTo(1));
        Assert.That(context.ChangeTracker.Entries<SurLaTableRecord>().Count(), Is.EqualTo(1));
    }

    [Test]
    public void Create_WithUnsetManualKey_ThrowsCreationExceptionAndDetachesRecord()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<ManualKeyRecord, Int32, TestDbContext>();
        var entity = new ManualKeyRecord { Name = "ABC", CreationMoment = DateTimeOffset.UtcNow };

        Assert.Throws<CreationException<ManualKeyRecord>>(() => handler.Create(entity, context));

        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.ChangeTracker.Entries<ManualKeyRecord>(), Is.Empty);
            Assert.That(context.ManualKey.Count(), Is.Zero);
        }
    }

    [Test]
    public async Task CreateAsync_WithUnsetManualKey_ThrowsCreationExceptionAndDetachesRecord()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var handler = new CreationHandler<ManualKeyRecord, Int32, TestDbContext>();
        var entity = new ManualKeyRecord { Name = "ABC", CreationMoment = DateTimeOffset.UtcNow };

        await Assert.ThrowsAsync<CreationException<ManualKeyRecord>>(async () => await handler.Create(entity, context, CancellationToken.None));

        Assert.That(context.ChangeTracker.Entries<ManualKeyRecord>(), Is.Empty);
    }

    [Test]
    public void Create_WithZeroManualKeyAndAllowDefaultIdentifier_AddsRecord()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<ManualKeyRecord, Int32, TestDbContext>(new CreationOptions<Int32>(allowDefaultIdentifier: true));
        var entity = new ManualKeyRecord { Identifier = 0, Name = "Unknown", CreationMoment = DateTimeOffset.UtcNow };

        var result = handler.Create(entity, context);

        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier, Is.Zero);
            Assert.That(context.ManualKey.Count(), Is.EqualTo(1));
        }
    }

    [Test]
    public void Create_WithOptionsAndIdentifierFactory_SetsIdentifierFromFactory()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("Creation_WithFactory").Options;
        using var context = new TestDbContext(options);
        var creationOptions = new CreationOptions<Int32>(() => 42);
        var handler = new CreationHandler<SurLaTableRecord, Int32, TestDbContext>(creationOptions);
        var entity = new SurLaTableRecord { Identifier = 0, Name = "Test", CreationMoment = DateTimeOffset.UtcNow };

        var result = handler.Create(entity, context);

        Assert.That(result.Identifier, Is.EqualTo(42));
    }

    [Test]
    public void Create_MappedWithStoreGeneratedKey_CopiesKeyToEntityAfterSave()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(new StoreKeyInterceptor(100)).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entity = new Customer { City = "London", CreationMoment = DateTimeOffset.UtcNow, Name = "Ada" };

        var temporary = handler.Create(entity, context).Identifier;

        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(temporary, Is.Negative);
            Assert.That(entity.Identifier, Is.EqualTo(100));
            Assert.That(context.Customers.Single().Id, Is.EqualTo(100));
        }
    }

    [Test]
    public async Task CreateAsync_MappedWithStoreGeneratedKey_CopiesKeyToEntityAfterSave()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(new StoreKeyInterceptor(200)).Options;
        using var uow = new UnitOfWork<TestDbContext>(new TestDbContext(options), true);
        var handler = new CreationHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var first = new Customer { City = "London", CreationMoment = DateTimeOffset.UtcNow, Name = "Ada" };
        var second = new Customer { City = "Paris", CreationMoment = DateTimeOffset.UtcNow, Name = "Grace" };

        await handler.Create([first, second], uow.Scope, CancellationToken.None);
        await uow.SaveChanges(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Identifier, Is.EqualTo(200));
            Assert.That(second.Identifier, Is.EqualTo(201));
        }
    }

    [Test]
    public void Create_UnmappedWithStoreGeneratedKey_CopiesKeyToEntityAfterSave()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(new StoreKeyInterceptor(300)).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<TicketRecord, Int32, TestDbContext>();
        var entity = new TicketRecord { CreationMoment = DateTimeOffset.UtcNow, Name = "Ticket" };

        handler.Create(entity, context);
        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entity.Identifier, Is.EqualTo(300));
            Assert.That(context.Tickets.Single().Id, Is.EqualTo(300));
        }
    }

    [Test]
    public void Create_MappedWithClientGeneratedKey_ConvertsKeyToValueObjectIdentifier()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<Tag, TagKey, TestDbContext, TagRecord>(null, new RecordMapper());
        var entity = new Tag { CreationMoment = DateTimeOffset.UtcNow, Name = "Urgent" };

        var result = handler.Create(entity, context);

        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier.Value, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.Identifier.Value, Is.EqualTo(context.Tags.Single().Id));
        }
    }

    [Test]
    public void Create_WithInt64Key_ConvertsKeyToInt32Identifier()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<CounterRecord, Int32, TestDbContext>();
        var entity = new CounterRecord { CreationMoment = DateTimeOffset.UtcNow };

        var result = handler.Create(entity, context);

        Assert.That(result.Identifier, Is.EqualTo((Int32) entity.Id).And.Not.Zero);
    }

    [Test]
    public void Create_WithIdentifierSet_ReturnsEntityIdentifier()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<Tag, TagKey, TestDbContext, TagRecord>(null, new RecordMapper());
        var key = new TagKey(Guid.NewGuid());
        var entity = new Tag { CreationMoment = DateTimeOffset.UtcNow, Identifier = key, Name = "Urgent" };

        var result = handler.Create(entity, context);

        context.SaveChanges();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier, Is.EqualTo(key));
            Assert.That(context.Tags.Single().Id, Is.EqualTo(key.Value));
        }
    }

    [Test]
    public void Create_StoreGeneratedKeyOfOtherIdentifierType_ThrowsNotSupportedExceptionAndDetachesRecord()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var handler = new CreationHandler<LedgerRecord, Int64, TestDbContext>();
        var entity = new LedgerRecord { CreationMoment = DateTimeOffset.UtcNow };

        Assert.Throws<NotSupportedException>(() => handler.Create(entity, context));
        Assert.That(context.ChangeTracker.Entries<LedgerRecord>(), Is.Empty);
    }
}
