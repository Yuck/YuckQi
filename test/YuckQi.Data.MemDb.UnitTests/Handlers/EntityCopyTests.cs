using System.Collections.Concurrent;
using NUnit.Framework;
using YuckQi.Data.MemDb.Handlers.Read;
using YuckQi.Data.MemDb.Handlers.Write;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects;

namespace YuckQi.Data.MemDb.UnitTests.Handlers;

public class EntityCopyTests
{
    [Test]
    public void Create_ThenMutateCreatedEntity_DoesNotChangeStore()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var entity = CreateOrder(1);

        var created = creator.Create(entity, new Object());

        created.Name = "Changed";
        created.Address.City = "Changed";
        created.Tags.Add("Changed");
        created.Quantities[0] = 99;

        var stored = entities[1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored, Is.Not.SameAs(created));
            Assert.That(stored.Name, Is.EqualTo("ABC"));
            Assert.That(stored.Address.City, Is.EqualTo("Pittsburgh"));
            Assert.That(stored.Tags, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(stored.Quantities, Is.EqualTo(new[] { 1, 2 }));
        }
    }

    [Test]
    public void Get_ThenMutateWithoutRevise_DoesNotChangeStore()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var retriever = new RetrievalHandler<Order, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(CreateOrder(1), scope);

        var retrieved = retriever.Get(1, scope);

        Assert.That(retrieved, Is.Not.Null);

        retrieved.Name = "Changed";
        retrieved.Address.City = "Changed";
        retrieved.Tags.Clear();
        retrieved.Lines[1] = "Changed";

        var reloaded = retriever.Get(1, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reloaded, Is.Not.SameAs(retrieved));
            Assert.That(reloaded?.Name, Is.EqualTo("ABC"));
            Assert.That(reloaded?.Address.City, Is.EqualTo("Pittsburgh"));
            Assert.That(reloaded?.Tags, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(reloaded?.Lines[1], Is.EqualTo("One"));
        }
    }

    [Test]
    public void GetList_ThenMutateWithoutRevise_DoesNotChangeStore()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var retriever = new RetrievalHandler<Order, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(CreateOrder(1), scope);

        retriever.GetList(scope).Single().Name = "Changed";
        retriever.GetList(new { Name = "ABC" }, scope).Single().Name = "Changed";

        Assert.That(entities[1].Name, Is.EqualTo("ABC"));
    }

    [Test]
    public void Search_ThenMutateWithoutRevise_DoesNotChangeStore()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var searcher = new SearchHandler<Order, Int32, Object>(entities);
        var scope = new Object();

        creator.Create(CreateOrder(1), scope);

        var found = searcher.Search(new { Name = "ABC" }, new Page(1, 10), new[] { new SortCriteria("Identifier", SortOrder.Ascending) }, scope);

        found.Items.Single().Name = "Changed";

        Assert.That(entities[1].Name, Is.EqualTo("ABC"));
    }

    [Test]
    public void Revise_ThenMutateRevisedEntity_DoesNotChangeStore()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var reviser = new RevisionHandler<Order, Int32, Object>(entities);
        var scope = new Object();
        var entity = CreateOrder(1);

        creator.Create(entity, scope);

        entity.Name = "Revised";

        var revised = reviser.Revise(entity, scope);

        revised.Name = "Changed";

        Assert.That(entities[1].Name, Is.EqualTo("Revised"));
    }

    [Test]
    public void Get_WithSelfReference_PreservesCycle()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var retriever = new RetrievalHandler<Order, Int32, Object>(entities);
        var scope = new Object();
        var entity = CreateOrder(1);

        entity.Parent = entity;

        creator.Create(entity, scope);

        var retrieved = retriever.Get(1, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(retrieved?.Parent, Is.SameAs(retrieved));
            Assert.That(retrieved?.Parent, Is.Not.SameAs(entity));
        }
    }

    [Test]
    public void Get_WithSharedNestedObject_PreservesSharing()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var retriever = new RetrievalHandler<Order, Int32, Object>(entities);
        var scope = new Object();
        var entity = CreateOrder(1);

        entity.BillingAddress = entity.Address;

        creator.Create(entity, scope);

        var retrieved = retriever.Get(1, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(retrieved?.BillingAddress, Is.SameAs(retrieved?.Address));
            Assert.That(retrieved?.Address, Is.Not.SameAs(entity.Address));
        }
    }

    [Test]
    public void Get_WithNullMembers_ReturnsNullMembers()
    {
        var entities = new ConcurrentDictionary<Int32, Order>();
        var creator = new CreationHandler<Order, Int32, Object>(entities);
        var retriever = new RetrievalHandler<Order, Int32, Object>(entities);
        var scope = new Object();
        var entity = new Order { Identifier = 1, Name = "ABC" };

        creator.Create(entity, scope);

        var retrieved = retriever.Get(1, scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(retrieved?.Name, Is.EqualTo("ABC"));
            Assert.That(retrieved?.BillingAddress, Is.Null);
            Assert.That(retrieved?.Parent, Is.Null);
        }
    }

    private static Order CreateOrder(Int32 identifier)
    {
        return new Order
        {
            Identifier = identifier,
            Name = "ABC",
            Address = new OrderAddress { City = "Pittsburgh" },
            Tags = ["A", "B"],
            Quantities = [1, 2],
            Lines = new Dictionary<Int32, String> { { 1, "One" } }
        };
    }

    public sealed class Order : IDomainEntity<Int32>, ICreationMoment, IRevisionMoment
    {
        public Int32 Identifier { get; set; }

        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String Name { get; set; } = String.Empty;

        public OrderAddress Address { get; set; } = new();

        public OrderAddress? BillingAddress { get; set; }

        public List<String> Tags { get; set; } = [];

        public Int32[] Quantities { get; set; } = [];

        public Dictionary<Int32, String> Lines { get; set; } = [];

        public Order? Parent { get; set; }
    }

    public sealed class OrderAddress
    {
        public String City { get; set; } = String.Empty;
    }
}
