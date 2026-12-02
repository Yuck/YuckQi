using System.Collections.Concurrent;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.MemDb.Handlers.Read;
using YuckQi.Data.MemDb.Handlers.Write;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.MemDb.UnitTests.Handlers.Read;

public class RetrievalHandlerTests
{
    [Test]
    public void Get_ByIdentifier_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var retrieved = retriever.Get(created.Identifier, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Values.ToList(), Does.Contain(created));
            Assert.That(retrieved?.Identifier, Is.EqualTo(created.Identifier));
        }
    }

    [Test]
    public void Get_ByObject_WhenMatch_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var parameters = new { Name = "ABC" };
        var retrieved = retriever.Get(parameters, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Values.ToList(), Does.Contain(created));
            Assert.That(retrieved?.Identifier, Is.EqualTo(created.Identifier));
        }
    }

    [Test]
    public void Get_ByObject_WhenNoMatch_ReturnsNull()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var parameters = new { Name = "ZZZ" };
        var retrieved = retriever.Get(parameters, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Values.ToList(), Does.Contain(created));
            Assert.That(retrieved, Is.Null);
        }
    }

    [Test]
    public void GetList_ByObject_WhenMatch_ContainsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var parameters = new { Name = "ABC" };
        var retrieved = retriever.GetList(parameters, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Values.ToList(), Does.Contain(created));
            Assert.That(retrieved, Contains.Item(created));
        }
    }

    [Test]
    public void GetList_ByObject_WhenNoMatch_DoesNotContainEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var parameters = new { Name = "ZZZ" };
        var retrieved = retriever.GetList(parameters, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entities.Values.ToList(), Does.Contain(created));
            Assert.That(retrieved, Does.Not.Contain(created));
        }
    }

    [Test]
    public void Get_ByObject_WithNullableIdentifier_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, scope);

        Int32? identifier = 2;
        var retrieved = retriever.Get(identifier, scope);

        Assert.That(retrieved?.Name, Is.EqualTo("DEF"));
    }

    [Test]
    public void Get_ByObject_WithMistypedIdentifier_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        Assert.Throws<ArgumentException>(() => retriever.Get(1L, scope));
    }

    [Test]
    public void GetList_ByObject_WithMistypedIdentifier_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        Assert.Throws<ArgumentException>(() => retriever.GetList(1L, scope));
    }

    [Test]
    public void Get_ByFilterCriteria_WhenEmpty_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        Assert.Throws<ArgumentException>(() => retriever.Get(Array.Empty<FilterCriteria>(), scope));
    }

    [Test]
    public void Get_ByFilterCriteria_WithUnknownOperation_WhenNoMatch_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        var parameters = new[] { new FilterCriteria("Name", "XYZ"), new FilterCriteria("Name", FilterOperation.Unknown, "ABC") };

        Assert.Throws<ArgumentException>(() => retriever.Get(parameters, scope));
    }

    [Test]
    public void GetList_ByFilterCriteria_WithUnknownOperation_WhenEmptyStore_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Unknown, "ABC") };

        Assert.Throws<ArgumentException>(() => retriever.GetList(parameters, new Object()));
    }

    [Test]
    public void GetList_ByFilterCriteria_WhenEmpty_Throws()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);

        Assert.Throws<ArgumentException>(() => retriever.GetList(Array.Empty<FilterCriteria>(), new Object()));
    }

    [Test]
    public void Get_ByIdentifier_NotFound_ReturnsDefault()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);

        var retrieved = retriever.Get(999, new Object());

        Assert.That(retrieved, Is.Null);
    }

    [Test]
    public async Task Get_ByIdentifier_Async_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        var created = creator.Create(entity, scope);
        var retrieved = await retriever.Get(created.Identifier, scope, CancellationToken.None);

        Assert.That(retrieved?.Identifier, Is.EqualTo(created.Identifier));
    }

    [Test]
    public async Task Get_ByFilterCriteria_Async_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        creator.Create(entity, scope);

        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var retrieved = await retriever.Get(parameters, scope, CancellationToken.None);

        Assert.That(retrieved?.Identifier, Is.EqualTo(1));
    }

    [Test]
    public async Task Get_ByObject_Async_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        creator.Create(entity, scope);

        var retrieved = await retriever.Get(new { Name = "ABC" }, scope, CancellationToken.None);

        Assert.That(retrieved?.Identifier, Is.EqualTo(1));
    }

    [Test]
    public void Get_ByFilterCriteria_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var entity = new SurLaTable { Identifier = 1, Name = "ABC" };

        creator.Create(entity, scope);

        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var retrieved = retriever.Get(parameters, scope);

        Assert.That(retrieved?.Identifier, Is.EqualTo(1));
    }

    [Test]
    public void GetList_NoParameters_ReturnsAll()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, scope);

        var retrieved = retriever.GetList(scope);

        Assert.That(retrieved, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task GetList_NoParameters_Async_ReturnsAll()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        var retrieved = await retriever.GetList(scope, CancellationToken.None);

        Assert.That(retrieved, Has.Count.EqualTo(1));
    }

    [Test]
    public void GetList_ByFilterCriteria_ReturnsMatchingEntities()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, scope);

        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var retrieved = retriever.GetList(parameters, scope);

        Assert.That(retrieved, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task GetList_ByFilterCriteria_Async_ReturnsMatchingEntities()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var retrieved = await retriever.GetList(parameters, scope, CancellationToken.None);

        Assert.That(retrieved, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task GetList_ByObject_Async_ReturnsMatchingEntities()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        var retrieved = await retriever.GetList(new { Name = "ABC" }, scope, CancellationToken.None);

        Assert.That(retrieved, Has.Count.EqualTo(1));
    }

    [Test]
    public void Get_ByExpression_ReturnsEntity()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();
        var name = "DEF";

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, scope);

        var retrieved = retriever.Get(t => t.Name == name, scope);

        Assert.That(retrieved?.Identifier, Is.EqualTo(2));
    }

    [Test]
    public void Get_ByExpression_WithOr_ThrowsNotSupportedException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        Assert.Throws<NotSupportedException>(() => retriever.Get(t => t.Name == "ABC" || t.Name == "DEF", scope));
    }

    [Test]
    public void GetList_ByExpression_WithMethodCall_ThrowsNotSupportedException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);

        Assert.Throws<NotSupportedException>(() => retriever.GetList(t => t.Name.StartsWith("A"), scope));
    }

    [Test]
    public void GetList_ByExpression_WithMemberOnBothSides_ThrowsNotSupportedException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);

        Assert.Throws<NotSupportedException>(() => retriever.GetList(t => t.Name == t.Name, new Object()));
    }

    [Test]
    public async Task GetList_ByExpression_Async_ReturnsMatchingEntities()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, scope);

        var retrieved = await retriever.GetList(t => t.Identifier > 1, scope, CancellationToken.None);

        Assert.That(retrieved.Select(t => t.Identifier), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Get_ByExpression_WithMultipleMatches_ThrowsInvalidOperationException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "ABC" }, scope);

        Assert.Throws<InvalidOperationException>(() => retriever.Get(t => t.Name == "ABC", scope));
    }

    [Test]
    public void Get_ByFilterCriteria_WithMultipleMatches_ThrowsInvalidOperationException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var creator = new CreationHandler<SurLaTable, Int32, Object>(entities);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, scope);
        creator.Create(new SurLaTable { Identifier = 2, Name = "ABC" }, scope);

        Assert.Throws<InvalidOperationException>(() => retriever.Get(new[] { new FilterCriteria("Name", "ABC") }, scope));
    }

    [Test]
    public void Get_WithNullScope_ThrowsArgumentNullException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentNullException>(() => retriever.Get(1, null));
            Assert.Throws<ArgumentNullException>(() => retriever.Get(t => t.Name == "ABC", null));
            Assert.Throws<ArgumentNullException>(() => retriever.Get(new[] { new FilterCriteria("Name", "ABC") }, null));
            Assert.Throws<ArgumentNullException>(() => retriever.Get(new { Name = "ABC" }, null));
            Assert.Throws<ArgumentNullException>(() => retriever.GetList(null));
            Assert.Throws<ArgumentNullException>(() => retriever.GetList(t => t.Name == "ABC", null));
            Assert.Throws<ArgumentNullException>(() => retriever.GetList(new { Name = "ABC" }, null));
        }
    }

    [Test]
    public void GetList_WithNullScope_Async_ThrowsArgumentNullException()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable>();
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);

        Assert.Throws<ArgumentNullException>(() => retriever.GetList(scope: null, cancellationToken: CancellationToken.None));
    }

    public record SurLaTable : DomainEntityBase<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String Name { get; set; } = String.Empty;
    }
}
