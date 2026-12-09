using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;
using YuckQi.Data.Sql.EntityFramework.Handlers.Write;
using YuckQi.Domain.ValueObjects;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Read;

public class UnsavedChangesTests
{
    private static readonly FilterCriteria[] Filter = [new("Name", "A")];

    [Test]
    public void Get_AfterDeleteInSameContext_ReturnsNull()
    {
        using var context = CreateContext();
        var handler = new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>();

        Delete(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Get(1, context), Is.Null);
            Assert.That(handler.Get(Filter, context), Is.Null);
            Assert.That(handler.GetList(context).Select(t => t.Id), Is.EqualTo(new[] { 2 }));
        }
    }

    [Test]
    public async Task GetAsync_AfterDeleteInSameContext_ReturnsNull()
    {
        await using var context = CreateContext();
        var handler = new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>();

        Delete(context);

        var byIdentifier = await handler.Get(1, context, CancellationToken.None);
        var byFilter = await handler.Get(Filter, context, CancellationToken.None);
        var list = await handler.GetList(context, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(byIdentifier, Is.Null);
            Assert.That(byFilter, Is.Null);
            Assert.That(list.Select(t => t.Id), Is.EqualTo(new[] { 2 }));
        }
    }

    [Test]
    public void Search_AfterDeleteInSameContext_OmitsDeletedEntity()
    {
        using var context = CreateContext();

        Delete(context);

        var result = new SearchHandler<SurLaTableRecord, Int32, TestDbContext>().Search([], new Page(1, 10), [], context);

        Assert.That(result.Items.Select(t => t.Id), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Get_AfterCreateInSameContext_ReturnsEntity()
    {
        using var context = CreateContext();

        new CreationHandler<SurLaTableRecord, Int32, TestDbContext>().Create(new SurLaTableRecord { CreationMoment = DateTimeOffset.UtcNow, Id = 3, Name = "C" }, context);

        Assert.That(new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>().Get(3, context), Is.Not.Null);
    }

    private static TestDbContext CreateContext()
    {
        var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase($"{Guid.NewGuid()}").Options);

        context.SurLaTable.Add(new SurLaTableRecord { Id = 1, Name = "A" });
        context.SurLaTable.Add(new SurLaTableRecord { Id = 2, Name = "B" });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        return context;
    }

    private static void Delete(TestDbContext context)
    {
        var record = context.SurLaTable.Single(t => t.Id == 1);

        new PhysicalDeletionHandler<SurLaTableRecord, Int32, TestDbContext>().Delete(record, context);
    }
}
