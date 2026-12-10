using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;
using YuckQi.Data.Sql.EntityFramework.Handlers.Write;
using YuckQi.Data.Sorting;
using YuckQi.Domain.ValueObjects;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Read;

public class UntrackedResultsTests
{
    [Test]
    public void Get_ChangedWithoutRevise_IsNotSaved()
    {
        var options = CreateOptions();

        using (var context = new TestDbContext(options))
        {
            var entity = new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>().Get(1, context) ?? throw new AssertionException("Record not found.");

            entity.Name = "changed but never revised";
            context.SaveChanges();

            Assert.That(context.SurLaTable.Local.Single().Name, Is.EqualTo("A"));
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.SurLaTable.Single(t => t.Id == 1).Name, Is.EqualTo("A"));
    }

    [Test]
    public async Task GetListAndSearch_ChangedWithoutRevise_AreNotSaved()
    {
        var options = CreateOptions();

        await using (var context = new TestDbContext(options))
        {
            var listed = await new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>().GetList(context, CancellationToken.None);
            var found = await new SearchHandler<SurLaTableRecord, Int32, TestDbContext>().Search([], new Page(1, 10), [], context, CancellationToken.None);

            foreach (var entity in listed.Concat(found.Items))
                entity.Name = "changed";

            await context.SaveChangesAsync();
        }

        await using var verification = new TestDbContext(options);

        Assert.That(verification.SurLaTable.Select(t => t.Name), Is.EquivalentTo(new[] { "A", "B" }));
    }

    [Test]
    public void Get_ThenRevise_SavesOnlyChangedValues()
    {
        var options = CreateOptions();

        using (var context = new TestDbContext(options))
        {
            var entity = new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>().Get(1, context) ?? throw new AssertionException("Record not found.");

            entity.Name = "revised";
            new RevisionHandler<SurLaTableRecord, Int32, TestDbContext>(null).Revise(entity, context);

            var entry = context.ChangeTracker.Entries<SurLaTableRecord>().Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry.Property(t => t.Name).IsModified, Is.True);
                Assert.That(entry.Property(t => t.CreationMoment).IsModified, Is.False);
            }

            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.SurLaTable.Single(t => t.Id == 1).Name, Is.EqualTo("revised"));
    }

    [Test]
    public void Search_WithOwnedReference_CopiesOwnedValues()
    {
        var options = CreateOptions();

        using (var context = new TestDbContext(options))
        {
            var person = new SearchHandler<PersonRecord, Int32, TestDbContext>().Search([], new Page(1, 10), [], context).Items.Single();
            var tracked = context.People.Local.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(person, Is.Not.SameAs(tracked));
                Assert.That(person.Address, Is.Not.SameAs(tracked.Address));
                Assert.That(person.Address.City, Is.EqualTo("Lisbon"));
            }

            person.Address.City = "changed";
            context.SaveChanges();
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.People.Single().Address.City, Is.EqualTo("Lisbon"));
    }

    [Test]
    public void Get_AfterCreateInSameContext_ReturnsCopy()
    {
        using var context = new TestDbContext(CreateOptions());
        var created = new SurLaTableRecord { CreationMoment = DateTimeOffset.UtcNow, Id = 3, Name = "C" };

        new CreationHandler<SurLaTableRecord, Int32, TestDbContext>().Create(created, context);

        var entity = new RetrievalHandler<SurLaTableRecord, Int32, TestDbContext>().Get(3, context) ?? throw new AssertionException("Record not found.");

        entity.Name = "changed";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entity, Is.Not.SameAs(created));
            Assert.That(created.Name, Is.EqualTo("C"));
        }
    }

    [Test]
    public async Task GetListAndSearch_WithKeylessRecord_ReturnsRecords()
    {
        await using var context = new TestDbContext(CreateOptions());

        var listed = await new RetrievalHandler<SurLaTableViewRecord, Int32, TestDbContext>().GetList(context, CancellationToken.None);
        var found = await new SearchHandler<SurLaTableViewRecord, Int32, TestDbContext>().Search([], new Page(1, 10), [new SortCriteria("Name", SortOrder.Ascending)], context, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listed.Select(t => t.Name), Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(found.Items.Select(t => t.Name), Is.EqualTo(new[] { "A", "B" }));
        }
    }

    [Test]
    public void Get_WithLoadedNavigations_CopiesRelatedRecords()
    {
        var options = CreateOptions();

        using (var context = new TestDbContext(options))
        {
            var tracked = context.Members.OrderBy(t => t.Id).ToList();
            var team = new RetrievalHandler<TeamRecord, Int32, TestDbContext>().Get(1, context) ?? throw new AssertionException("Record not found.");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.Members.Select(t => t.Name), Is.EquivalentTo(new[] { "Ada", "Grace" }));
                Assert.That(team.Members.Any(t => tracked.Any(u => ReferenceEquals(t, u))), Is.False);
                Assert.That(team.Members.Select(t => t.Team), Has.All.SameAs(team));
            }

            team.Members[0].Name = "changed";
            context.SaveChanges();

            Assert.That(tracked.Select(t => t.Name), Is.EqualTo(new[] { "Ada", "Grace" }));
        }

        using var verification = new TestDbContext(options);

        Assert.That(verification.Members.Select(t => t.Name), Is.EquivalentTo(new[] { "Ada", "Grace" }));
    }

    private static DbContextOptions<TestDbContext> CreateOptions()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase($"{Guid.NewGuid()}").Options;

        using var context = new TestDbContext(options);

        context.SurLaTable.Add(new SurLaTableRecord { Id = 1, Name = "A" });
        context.SurLaTable.Add(new SurLaTableRecord { Id = 2, Name = "B" });
        context.People.Add(new PersonRecord { Address = new PersonAddress { City = "Lisbon" }, FirstName = "Ada", Id = 1, LastName = "Lovelace" });
        context.Teams.Add(new TeamRecord { Id = 1, Members = [new MemberRecord { Id = 1, Name = "Ada" }, new MemberRecord { Id = 2, Name = "Grace" }], Name = "Analysts" });
        context.SaveChanges();

        return options;
    }
}
