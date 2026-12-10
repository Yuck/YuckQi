using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;
using YuckQi.Data.Sql.EntityFramework.Handlers.Write;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Write;

public class PhysicalDeletionHandlerTests
{
    [Test]
    public async Task Delete_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new Mock<IMapper>().Object);
        var entity = new Customer { Identifier = 1, Name = "Ada" };

        var exception = Assert.Throws<RecordMappingException<Customer, CustomerRecord>>(() => handler.Delete(entity, context));
        await Assert.ThrowsAsync<RecordMappingException<Customer, CustomerRecord>>(() => handler.Delete(entity, context, CancellationToken.None));

        Assert.That(exception?.Message, Does.Contain(nameof(Customer)).And.Contain(nameof(CustomerRecord)));
    }

    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext, SurLaTableRecord>(new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Delete_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC" };

        Assert.Throws<ArgumentNullException>(() => handler.Delete(entity, null));
    }

    [Test]
    public async Task DeleteAsync_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Identifier = 1, Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.Delete(entity, null, CancellationToken.None));
    }

    [Test]
    public void Delete_WithScope_RemovesEntityAndReturnsIt()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new TestDbContext(options);
        var entity = new SurLaTableRecord { Id = 1, Name = "ToDelete" };
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();

        context.SurLaTable.Add(entity);
        context.SaveChanges();

        var result = handler.Delete(entity, context);

        context.SaveChanges();

        Assert.That(result, Is.EqualTo(entity));
        Assert.That(context.SurLaTable.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task DeleteAsync_WithScope_RemovesEntityAndReturnsIt()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new TestDbContext(options);
        var entity = new SurLaTableRecord { Id = 1, Name = "ToDelete" };
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();

        context.SurLaTable.Add(entity);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await handler.Delete(entity, context, CancellationToken.None);

        await context.SaveChangesAsync(CancellationToken.None);

        Assert.That(result, Is.EqualTo(entity));
        Assert.That(await context.SurLaTable.CountAsync(CancellationToken.None), Is.EqualTo(0));
    }

    [Test]
    public void Delete_MappedAfterTrackedGet_RemovesRecord()
    {
        var options = CreateOptions();
        var retrieval = new RetrievalHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());

        SeedCustomer(options);

        using (var context = new TestDbContext(options))
        {
            var entity = retrieval.Get(1, context) ?? throw new AssertionException("Customer not found.");

            handler.Delete(entity, context);
            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.Customers.Count(), Is.Zero);
    }

    [Test]
    public async Task DeleteAsync_MappedWithoutTrackedRecord_RemovesRecord()
    {
        var options = CreateOptions();
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var entity = new Customer { Identifier = 1, Version = 1 };

        SeedCustomer(options);

        await using (var context = new TestDbContext(options))
        {
            await handler.Delete(entity, context, CancellationToken.None);
            await context.SaveChangesAsync(CancellationToken.None);
        }

        await using var verification = new TestDbContext(options);

        Assert.That(await verification.Customers.CountAsync(CancellationToken.None), Is.Zero);
    }

    [Test]
    public void Delete_WithStaleConcurrencyToken_ThrowsDbUpdateConcurrencyExceptionOnSave()
    {
        var options = CreateOptions();
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var entity = new Customer { Identifier = 1, Version = 0 };

        SeedCustomer(options);

        using var context = new TestDbContext(options);

        handler.Delete(entity, context);

        Assert.Throws<DbUpdateConcurrencyException>(() => context.SaveChanges());
    }

    [Test]
    public void Delete_WhenRecordMissing_ThrowsPhysicalDeletionException()
    {
        var options = CreateOptions();
        using var context = new TestDbContext(options);
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var entity = new Customer { Identifier = 7 };

        Assert.Throws<PhysicalDeletionException<Customer, Int32>>(() => handler.Delete(entity, context));
    }

    [Test]
    public async Task DeleteAsync_WhenRecordMissing_ThrowsPhysicalDeletionException()
    {
        var options = CreateOptions();
        await using var context = new TestDbContext(options);
        var handler = new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>();
        var entity = new SurLaTableRecord { Id = 7, Name = "Nobody" };

        await Assert.ThrowsAsync<PhysicalDeletionException<SurLaTableRecord, Int32>>(() => handler.Delete(entity, context, CancellationToken.None));
    }

    [Test]
    public void Delete_WhenAlreadyDeleted_ThrowsPhysicalDeletionException()
    {
        var options = CreateOptions();
        var handler = new PhysicalDeletionHandler<Customer, Int32, TestDbContext, CustomerRecord>(new RecordMapper());
        var entity = new Customer { Identifier = 1, Version = 1 };

        SeedCustomer(options);

        using var context = new TestDbContext(options);

        handler.Delete(entity, context);

        Assert.Throws<PhysicalDeletionException<Customer, Int32>>(() => handler.Delete(entity, context));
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
