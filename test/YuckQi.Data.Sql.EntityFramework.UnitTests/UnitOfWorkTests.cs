using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

public class UnitOfWorkTests
{
    [Test]
    public void Constructor_WithNullContext_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new UnitOfWork<TestDbContext>(null!));
    }

    [Test]
    public void Constructor_WithContext_CreatesInstance()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_Constructor").Options;
        using var context = new TestDbContext(options);

        var uow = new UnitOfWork<TestDbContext>(context);

        Assert.That(uow, Is.Not.Null);
        Assert.That(uow.Scope, Is.SameAs(context));
    }

    [Test]
    public void SaveChanges_CallsContextSaveChanges()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges").Options;
        using var context = new TestDbContext(options);
        var uow = new UnitOfWork<TestDbContext>(context);

        uow.SaveChanges();

        Assert.DoesNotThrow(() => uow.SaveChanges());
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_CallsContextSaveChangesAsync()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges_Async").Options;
        await using var context = new TestDbContext(options);
        var uow = new UnitOfWork<TestDbContext>(context);

        await uow.SaveChanges(CancellationToken.None);

        Assert.Pass();
    }

    [Test]
    public void SaveChanges_WhenOverridden_RunsAddedBehaviorAfterSave()
    {
        var calls = new List<String>();
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges_Overridden").Options;
        using var context = new TestDbContext(options);
        using IUnitOfWork<TestDbContext> uow = new FakeDerivedUnitOfWork(context, calls);

        context.SavedChanges += (_, _) => calls.Add("SavedChanges");
        context.SurLaTable.Add(new SurLaTableRecord { Id = 1, Name = "Whisk" });
        uow.SaveChanges();

        Assert.That(calls, Is.EqualTo(new[] { "SavedChanges", "AfterSaveChanges" }));
    }

    [Test]
    public void SaveChanges_WhenOverriddenAndSaveThrows_DoesNotRunAddedBehavior()
    {
        var calls = new List<String>();
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges_Overridden_Throws").Options;
        using var context = new TestDbContext(options);
        using IUnitOfWork<TestDbContext> uow = new FakeDerivedUnitOfWork(context, calls);

        context.SavingChanges += (_, _) => throw new DbUpdateException("Save failed.");

        Assert.Throws<DbUpdateException>(() => uow.SaveChanges());
        Assert.That(calls, Is.Empty);
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenOverridden_RunsAddedBehaviorAfterSave()
    {
        var calls = new List<String>();
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges_Async_Overridden").Options;
        await using var context = new TestDbContext(options);
        using IUnitOfWork<TestDbContext> uow = new FakeDerivedUnitOfWork(context, calls);

        context.SavedChanges += (_, _) => calls.Add("SavedChanges");
        context.SurLaTable.Add(new SurLaTableRecord { Id = 1, Name = "Whisk" });
        await uow.SaveChanges(CancellationToken.None);

        Assert.That(calls, Is.EqualTo(new[] { "SavedChanges", "AfterSaveChangesAsync" }));
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenOverriddenAndSaveThrows_DoesNotRunAddedBehavior()
    {
        var calls = new List<String>();
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_SaveChanges_Async_Overridden_Throws").Options;
        await using var context = new TestDbContext(options);
        using IUnitOfWork<TestDbContext> uow = new FakeDerivedUnitOfWork(context, calls);

        context.SavingChanges += (_, _) => throw new DbUpdateException("Save failed.");

        await Assert.ThrowsAsync<DbUpdateException>(() => uow.SaveChanges(CancellationToken.None));
        Assert.That(calls, Is.Empty);
    }

    [Test]
    public void Dispose_WithBorrowedContext_LeavesContextUsable()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_Dispose_Borrowed").Options;
        using var context = new TestDbContext(options);
        var uow = new UnitOfWork<TestDbContext>(context);

        uow.Dispose();

        Assert.DoesNotThrow(() => _ = context.Set<SurLaTableRecord>().Count());
    }

    [Test]
    public void Dispose_WithOwnedContext_DisposesContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase("UnitOfWork_Dispose_Owned").Options;
        var context = new TestDbContext(options);
        var uow = new UnitOfWork<TestDbContext>(context, true);

        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => _ = context.Set<SurLaTableRecord>().Count());
    }
}
