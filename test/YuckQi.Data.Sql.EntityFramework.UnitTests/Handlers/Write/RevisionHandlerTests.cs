using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;
using YuckQi.Data.Sql.EntityFramework.Handlers.Write;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Write;

public class RevisionHandlerTests
{
    [Test]
    public async Task Revise_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new Mock<IMapper>().Object);
        var entity = new Customer { Identifier = 1, Name = "Ada" };

        var exception = Assert.Throws<RecordMappingException<Customer, CustomerRecord>>(() => handler.Revise(entity, context));
        await Assert.ThrowsAsync<RecordMappingException<Customer, CustomerRecord>>(() => handler.Revise(entity, context, CancellationToken.None));

        Assert.That(exception?.Message, Does.Contain(nameof(Customer)).And.Contain(nameof(CustomerRecord)));
    }

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void ConstructorWithOptions_CreatesInstance()
    {
        var options = new RevisionOptions(PropertyHandling.Auto);
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(options);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext, SurLaTableRecord>(null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Revise_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC", RevisionMoment = DateTimeOffset.UtcNow };

        Assert.Throws<ArgumentNullException>(() => handler.Revise(entity, null));
    }

    [Test]
    public async Task ReviseAsync_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC", RevisionMoment = DateTimeOffset.UtcNow };

        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.Revise(entity, null, CancellationToken.None));
    }

    [Test]
    public void Revise_WithScope_UpdatesEntityAndReturnsIt()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var entity = new SurLaTableRecord { Id = 1, Name = "Old", RevisionMoment = DateTimeOffset.UtcNow };
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);

        context.SurLaTable.Add(entity);
        context.SaveChanges();
        entity.Name = "New";

        var result = handler.Revise(entity, context);

        Assert.That(result, Is.EqualTo(entity));
        var record = context.SurLaTable.Find(1);
        Assert.That(record?.Name, Is.EqualTo("New"));
    }

    [Test]
    public async Task ReviseAsync_WithScope_UpdatesEntityAndReturnsIt()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var entity = new SurLaTableRecord { Id = 1, Name = "Old", RevisionMoment = DateTimeOffset.UtcNow };
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);

        context.SurLaTable.Add(entity);
        await context.SaveChangesAsync(CancellationToken.None);
        entity.Name = "Updated";

        var result = await handler.Revise(entity, context, CancellationToken.None);

        Assert.That(result, Is.EqualTo(entity));
        var record = await context.SurLaTable.FindAsync([1], CancellationToken.None);
        Assert.That(record?.Name, Is.EqualTo("Updated"));
    }

    [Test]
    public void Revise_MappedAfterTrackedGet_UpdatesRecord()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        SeedCustomer(options);

        using (var context = new TestDbContext(options))
        {
            var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

            entity.City = "Paris";
            entity.Name = "Grace";
            entity.RevisionMoment = DateTimeOffset.UtcNow;

            handler.Revise(entity, context);
            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);
        var record = verification.Customers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Name, Is.EqualTo("Grace"));
            Assert.That(record.Address?.City, Is.EqualTo("Paris"));
        }
    }

    [Test]
    public async Task ReviseAsync_MappedWithoutTrackedRecord_UpdatesRecord()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entity = new Customer { City = "Paris", CreationMoment = DateTimeOffset.UnixEpoch, Identifier = 1, Name = "Grace", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 };

        SeedCustomer(options);

        await using (var context = new TestDbContext(options))
        {
            await handler.Revise(entity, context, CancellationToken.None);
            await context.SaveChangesAsync(CancellationToken.None);
        }

        await using var verification = new TestDbContext(options);
        var record = await verification.Customers.SingleAsync(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Name, Is.EqualTo("Grace"));
            Assert.That(record.Address?.City, Is.EqualTo("Paris"));
        }
    }

    [Test]
    public void Revise_MappedAfterTrackedGet_MarksOnlyChangedPropertiesModified()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        SeedCustomer(options);

        using var context = new TestDbContext(options);
        var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

        entity.Name = "Grace";

        handler.Revise(entity, context);

        var entry = context.ChangeTracker.Entries<CustomerRecord>().Single();
        var modified = entry.Properties.Where(t => t.IsModified).Select(t => t.Metadata.Name).ToList();
        var address = context.ChangeTracker.Entries<CustomerAddress>().Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(modified, Is.EqualTo(new[] { nameof(CustomerRecord.Name) }));
            Assert.That(address.State, Is.EqualTo(EntityState.Unchanged));
        }
    }

    [Test]
    public void Revise_ConcurrentRevisionsOfDifferentProperties_KeepsBothChanges()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        SeedCustomer(options);

        using var first = new TestDbContext(options);
        using var second = new TestDbContext(options);
        var renamed = retrieval.Get(1, first) ?? throw new AssertionException("Customer not found.");
        var moved = retrieval.Get(1, second) ?? throw new AssertionException("Customer not found.");

        renamed.Name = "Grace";
        moved.City = "Paris";

        handler.Revise(renamed, first);
        first.SaveChanges();
        handler.Revise(moved, second);
        second.SaveChanges();

        using var verification = new TestDbContext(options);
        var record = verification.Customers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Name, Is.EqualTo("Grace"));
            Assert.That(record.Address?.City, Is.EqualTo("Paris"));
        }
    }

    [Test]
    public void Revise_WithStaleConcurrencyToken_ThrowsDbUpdateConcurrencyExceptionOnSave()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entity = new Customer { City = "Paris", CreationMoment = DateTimeOffset.UnixEpoch, Identifier = 1, Name = "Grace", RevisionMoment = DateTimeOffset.UtcNow, Version = 0 };

        SeedCustomer(options);

        using var context = new TestDbContext(options);

        handler.Revise(entity, context);

        Assert.Throws<DbUpdateConcurrencyException>(() => context.SaveChanges());
    }

    [Test]
    public void Revise_WhenRecordMissing_ThrowsRevisionException()
    {
        var options = CreateOptions();
        using var context = new TestDbContext(options);
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entity = new Customer { Identifier = 7, Name = "Nobody", RevisionMoment = DateTimeOffset.UtcNow };

        Assert.Throws<RevisionException<Customer, Int32>>(() => handler.Revise(entity, context));
        Assert.That(context.ChangeTracker.Entries(), Is.Empty);
    }

    [Test]
    public async Task ReviseAsync_WhenRecordMissing_ThrowsRevisionException()
    {
        var options = CreateOptions();
        await using var context = new TestDbContext(options);
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);
        var entity = new SurLaTableRecord { Id = 7, Name = "Nobody", RevisionMoment = DateTimeOffset.UtcNow };

        await Assert.ThrowsAsync<RevisionException<SurLaTableRecord, Int32>>(() => handler.Revise(entity, context, CancellationToken.None));
    }

    [Test]
    public void Revise_UnmappedUntrackedInstance_UpdatesTrackedRecord()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null);

        using (var seed = new TestDbContext(options))
        {
            seed.SurLaTable.Add(new SurLaTableRecord { Id = 1, Name = "Old" });
            seed.SaveChanges();
        }

        using var context = new TestDbContext(options);
        var tracked = context.SurLaTable.Single();
        var detached = new SurLaTableRecord { Id = 1, Name = "New", RevisionMoment = DateTimeOffset.UtcNow };

        handler.Revise(detached, context);
        context.SaveChanges();

        Assert.That(tracked.Name, Is.EqualTo("New"));
    }

    [Test]
    public void Revise_MappedAfterCreateBeforeSave_KeepsStoreGeneratedKey()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(new StoreKeyInterceptor(500)).Options;
        using var context = new TestDbContext(options);
        var creation = new CreationHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entity = new Customer { City = "London", CreationMoment = DateTimeOffset.UtcNow, Name = "Ada" };

        creation.Create(entity, context);
        entity.Name = "Grace";
        entity.RevisionMoment = DateTimeOffset.UtcNow;
        handler.Revise(entity, context);
        context.SaveChanges();

        var record = context.Customers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Id, Is.EqualTo(500));
            Assert.That(record.Name, Is.EqualTo("Grace"));
            Assert.That(entity.Identifier, Is.EqualTo(500));
        }
    }

    [Test]
    public void Revise_MappedAfterTrackedGetWithStaleConcurrencyToken_ThrowsDbUpdateConcurrencyExceptionOnSave()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        SeedCustomer(options);

        using var context = new TestDbContext(options);
        var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

        entity.Name = "Grace";
        entity.Version = 0;

        handler.Revise(entity, context);

        Assert.Throws<DbUpdateConcurrencyException>(() => context.SaveChanges());
    }

    [Test]
    public void Revise_ClearingOwnedReference_RemovesOwnedValues()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        SeedCustomer(options);

        using (var context = new TestDbContext(options))
        {
            var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

            entity.City = String.Empty;

            handler.Revise(entity, context);
            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.Customers.Single().Address, Is.Null);
    }

    [Test]
    public void Revise_SettingOwnedReference_AddsOwnedValues()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());

        using (var seed = new TestDbContext(options))
        {
            seed.Customers.Add(new CustomerRecord { Address = null, Id = 1, Name = "Ada", Version = 1 });
            seed.SaveChanges();
        }

        using (var context = new TestDbContext(options))
        {
            var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

            entity.City = "Paris";

            handler.Revise(entity, context);
            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.Customers.Single().Address?.City, Is.EqualTo("Paris"));
    }

    [Test]
    public void Revise_BatchOfUntrackedEntities_UpdatesEveryRecord()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entities = Enumerable.Range(1, 3).Select(t => new Customer { City = "Paris", Identifier = t, Name = $"Customer {t}", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 }).ToList();

        using (var seed = new TestDbContext(options))
        {
            seed.Customers.AddRange(entities.Select(t => new CustomerRecord { Address = new CustomerAddress { City = "London" }, Id = t.Identifier, Name = "Old", Version = 1 }));
            seed.SaveChanges();
        }

        using (var context = new TestDbContext(options))
        {
            handler.Revise(entities, context);

            Assert.That(context.ChangeTracker.Entries<CustomerRecord>().Count(), Is.EqualTo(3));

            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.Customers.Select(t => t.Name).OrderBy(t => t), Is.EqualTo(entities.Select(t => t.Name)));
    }

    [Test]
    public void Revise_BatchesOfDifferentKeys_CompilesQueryOnce()
    {
        var recorder = new QueryExpressionRecorder();
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(recorder).Options;
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entities = Enumerable.Range(1, 3).Select(t => new Customer { City = "Paris", Identifier = t, Name = $"Customer {t}", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 }).ToList();

        using var context = new TestDbContext(options);

        context.Customers.AddRange(entities.Select(t => new CustomerRecord { Address = new CustomerAddress { City = "London" }, Id = t.Identifier, Name = "Old", Version = 1 }));
        context.SaveChanges();
        context.ChangeTracker.Clear();
        recorder.Expressions.Clear();

        handler.Revise(entities.Take(2), context);
        handler.Revise(entities.Skip(2), context);

        Assert.That(recorder.Expressions, Has.Count.EqualTo(1));
    }

    [Test]
    public void Revise_BatchOfManyKeys_LoadsRecordsInChunks()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entities = Enumerable.Range(1, 1001).Select(t => new Customer { City = "Paris", Identifier = t, Name = $"Customer {t}", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 }).ToList();

        using (var seed = new TestDbContext(options))
        {
            seed.Customers.AddRange(entities.Select(t => new CustomerRecord { Address = new CustomerAddress { City = "London" }, Id = t.Identifier, Name = "Old", Version = 1 }));
            seed.SaveChanges();
        }

        using var context = new SetCountingDbContext(options);

        handler.Revise(entities, context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.SetCount, Is.EqualTo(entities.Count + 2));
            Assert.That(context.ChangeTracker.Entries<CustomerRecord>().Count(t => t.State == EntityState.Modified), Is.EqualTo(entities.Count));
        }
    }

    [Test]
    public async Task ReviseAsync_BatchOfManyKeys_LoadsRecordsInChunks()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var entities = Enumerable.Range(1, 1001).Select(t => new Customer { City = "Paris", Identifier = t, Name = $"Customer {t}", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 }).ToList();

        using (var seed = new TestDbContext(options))
        {
            seed.Customers.AddRange(entities.Select(t => new CustomerRecord { Address = new CustomerAddress { City = "London" }, Id = t.Identifier, Name = "Old", Version = 1 }));
            seed.SaveChanges();
        }

        using var context = new SetCountingDbContext(options);

        await handler.Revise(entities, context, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.SetCount, Is.EqualTo(entities.Count + 2));
            Assert.That(context.ChangeTracker.Entries<CustomerRecord>().Count(t => t.State == EntityState.Modified), Is.EqualTo(entities.Count));
        }
    }

    [Test]
    public async Task ReviseAsync_BatchWithMissingRecord_ThrowsRevisionException()
    {
        var options = CreateOptions();
        var handler = new RevisionHandler<Customer, Int32, TestDbContext, CustomerRecord>(null, new RecordMapper());
        var existing = new Customer { City = "Paris", Identifier = 1, Name = "Grace", RevisionMoment = DateTimeOffset.UtcNow, Version = 1 };
        var missing = new Customer { City = "Paris", Identifier = 7, Name = "Nobody", RevisionMoment = DateTimeOffset.UtcNow };

        SeedCustomer(options);

        await using var context = new TestDbContext(options);

        await Assert.ThrowsAsync<RevisionException<Customer, Int32>>(() => handler.Revise([existing, missing], context, CancellationToken.None));
    }

    private static DbContextOptions<TestDbContext> CreateOptions()
    {
        return new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    }

    private static void SeedCustomer(DbContextOptions<TestDbContext> options)
    {
        using var context = new TestDbContext(options);

        context.Customers.Add(new CustomerRecord { Address = new CustomerAddress { City = "London" }, Id = 1, Name = "Ada", Version = 1 });
        context.SaveChanges();
    }
}
