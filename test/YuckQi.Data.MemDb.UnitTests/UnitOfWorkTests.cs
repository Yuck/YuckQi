using System.Collections;
using System.Collections.Concurrent;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.MemDb.Handlers.Read;
using YuckQi.Data.MemDb.Handlers.Write;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.MemDb.UnitTests;

public class UnitOfWorkTests
{
    [Test]
    public void Constructor_WithEntities_CreatesInstance()
    {
        var entities = new Dictionary<Type, IDictionary>
        {
            { typeof(SurLaTable), new ConcurrentDictionary<Int32, SurLaTable>() }
        };
        var uow = new UnitOfWork<Object>(entities);

        Assert.That(uow, Is.Not.Null);
        Assert.That(uow.Scope, Is.Not.Null);
    }

    [Test]
    public void Constructor_WithEntitiesAndScope_CreatesInstance()
    {
        var entities = new Dictionary<Type, IDictionary>
        {
            { typeof(SurLaTable), new ConcurrentDictionary<Int32, SurLaTable>() }
        };
        var scope = new Object();
        var uow = new UnitOfWork<Object>(entities, scope);

        Assert.That(uow.Scope, Is.SameAs(scope));
    }

    [Test]
    public void Dispose_DoesNotThrow()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var uow = new UnitOfWork<Object>(entities);

        Assert.DoesNotThrow(() => uow.Dispose());
    }

    [Test]
    public void SaveChanges_DoesNotThrow()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var uow = new UnitOfWork<Object>(entities);

        Assert.DoesNotThrow(() => uow.SaveChanges());
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_DoesNotThrow()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var uow = new UnitOfWork<Object>(entities);

        await Assert.DoesNotThrowAsync(() => uow.SaveChanges(CancellationToken.None));
    }

    [Test]
    public void GetEntities_WithValidType_ReturnsDictionary()
    {
        var dictionary = new ConcurrentDictionary<Int32, SurLaTable>();
        dictionary.TryAdd(1, new SurLaTable { Identifier = 1, Name = "ABC" });
        var entities = new Dictionary<Type, IDictionary>
        {
            { typeof(SurLaTable), dictionary }
        };
        var uow = new UnitOfWork<Object>(entities);

        var result = uow.GetEntities<SurLaTable, Int32>();

        Assert.That(result, Has.Count.EqualTo(1));
    }

    [Test]
    public void GetEntities_WithMissingType_ThrowsKeyNotFoundException()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var uow = new UnitOfWork<Object>(entities);

        Assert.Throws<KeyNotFoundException>(() => uow.GetEntities<SurLaTable, Int32>());
    }

    [Test]
    public void GetEntities_WithInvalidCast_ThrowsInvalidCastException()
    {
        var entities = new Dictionary<Type, IDictionary>
        {
            { typeof(SurLaTable), new Hashtable() }
        };
        var uow = new UnitOfWork<Object>(entities);

        Assert.Throws<InvalidCastException>(() => uow.GetEntities<SurLaTable, Int32>());
    }

    [Test]
    public void NonGenericConstructor_WithEntities_CreatesInstance()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var uow = new UnitOfWork(entities);

        Assert.That(uow, Is.Not.Null);
    }

    [Test]
    public void NonGenericConstructor_WithEntitiesAndScope_CreatesInstance()
    {
        var entities = new Dictionary<Type, IDictionary>();
        var scope = new Object();
        var uow = new UnitOfWork(entities, scope);

        Assert.That(uow.Scope, Is.SameAs(scope));
    }

    [Test]
    public void GetEntities_WithMistypedIdentifier_ThrowsDescriptiveInvalidCastException()
    {
        var entities = new Dictionary<Type, IDictionary>
        {
            { typeof(SurLaTable), new ConcurrentDictionary<Int64, SurLaTable>() }
        };
        var uow = new UnitOfWork<Object>(entities);

        var exception = Assert.Throws<InvalidCastException>(() => uow.GetEntities<SurLaTable, Int32>());

        Assert.That(exception.Message, Does.Contain("ConcurrentDictionary<Int32, SurLaTable>"));
    }

    [Test]
    public void GetEntities_CalledTwice_ReturnsSameDictionary()
    {
        var uow = new UnitOfWork<Object>(CreateRegistry(new ConcurrentDictionary<Int32, SurLaTable>()));
        var first = uow.GetEntities<SurLaTable, Int32>();
        var second = uow.GetEntities<SurLaTable, Int32>();

        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void GetEntities_ConstructsHandlersWithoutCasts()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        var uow = new UnitOfWork<Object>(CreateRegistry(store));
        var creator = new CreationHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>());
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>());

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, uow.Scope);

        Assert.That(retriever.Get(1, uow.Scope)?.Name, Is.EqualTo("ABC"));
    }

    [Test]
    public void Create_BeforeSaveChanges_IsNotInStore()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        var uow = new UnitOfWork<Object>(CreateRegistry(store));
        var creator = new CreationHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>());

        creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, uow.Scope);

        Assert.That(store, Is.Empty);
    }

    [Test]
    public void Dispose_WithoutSaveChanges_DiscardsWrites()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        store.TryAdd(1, new SurLaTable { Identifier = 1, Name = "ABC" });
        store.TryAdd(2, new SurLaTable { Identifier = 2, Name = "DEF" });

        using (var uow = new UnitOfWork<Object>(CreateRegistry(store)))
        {
            var entities = uow.GetEntities<SurLaTable, Int32>();

            new CreationHandler<SurLaTable, Int32, Object>(entities).Create(new SurLaTable { Identifier = 3, Name = "GHI" }, uow.Scope);
            new RevisionHandler<SurLaTable, Int32, Object>(entities).Revise(new SurLaTable { Identifier = 1, Name = "Changed" }, uow.Scope);
            new PhysicalDeletionHandler<SurLaTable, Int32, Object>(entities).Delete(new SurLaTable { Identifier = 2 }, uow.Scope);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(store.Keys.Order(), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(store[1].Name, Is.EqualTo("ABC"));
        }
    }

    [Test]
    public void SaveChanges_AppliesCreationsRevisionsAndDeletions()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        store.TryAdd(1, new SurLaTable { Identifier = 1, Name = "ABC" });
        store.TryAdd(2, new SurLaTable { Identifier = 2, Name = "DEF" });

        using (var uow = new UnitOfWork<Object>(CreateRegistry(store)))
        {
            var entities = uow.GetEntities<SurLaTable, Int32>();

            new CreationHandler<SurLaTable, Int32, Object>(entities).Create(new SurLaTable { Identifier = 3, Name = "GHI" }, uow.Scope);
            new RevisionHandler<SurLaTable, Int32, Object>(entities).Revise(new SurLaTable { Identifier = 1, Name = "Changed" }, uow.Scope);
            new PhysicalDeletionHandler<SurLaTable, Int32, Object>(entities).Delete(new SurLaTable { Identifier = 2 }, uow.Scope);

            uow.SaveChanges();
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(store.Keys.Order(), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(store[1].Name, Is.EqualTo("Changed"));
            Assert.That(store[3].Name, Is.EqualTo("GHI"));
        }
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_AppliesWrites()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        using var uow = new UnitOfWork<Object>(CreateRegistry(store));

        new CreationHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>()).Create(new SurLaTable { Identifier = 1, Name = "ABC" }, uow.Scope);

        await uow.SaveChanges(CancellationToken.None);

        Assert.That(store.Keys, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void SaveChanges_ThenMoreWritesWithoutSaving_DiscardsOnlyLaterWrites()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();

        using (var uow = new UnitOfWork<Object>(CreateRegistry(store)))
        {
            var creator = new CreationHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>());

            creator.Create(new SurLaTable { Identifier = 1, Name = "ABC" }, uow.Scope);

            uow.SaveChanges();

            creator.Create(new SurLaTable { Identifier = 2, Name = "DEF" }, uow.Scope);
        }

        Assert.That(store.Keys, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void SaveChanges_ThenRead_SeesChangesCommittedByOtherUnits()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        var registry = CreateRegistry(store);
        using var first = new UnitOfWork<Object>(registry);
        using var second = new UnitOfWork<Object>(registry);
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(first.GetEntities<SurLaTable, Int32>());

        new CreationHandler<SurLaTable, Int32, Object>(second.GetEntities<SurLaTable, Int32>()).Create(new SurLaTable { Identifier = 1, Name = "ABC" }, second.Scope);

        second.SaveChanges();

        var before = retriever.Get(1, first.Scope);

        first.SaveChanges();

        var after = retriever.Get(1, first.Scope);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before, Is.Null);
            Assert.That(after?.Name, Is.EqualTo("ABC"));
        }
    }

    [Test]
    public void SaveChanges_WhenOtherUnitCreatedSameIdentifier_ThrowsCreationExceptionAndAppliesNothing()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        var others = new ConcurrentDictionary<Int32, OtherTable>();
        var registry = new Dictionary<Type, IDictionary> { { typeof(OtherTable), others }, { typeof(SurLaTable), store } };
        using var first = new UnitOfWork<Object>(registry);
        using var second = new UnitOfWork<Object>(registry);

        new CreationHandler<OtherTable, Int32, Object>(first.GetEntities<OtherTable, Int32>()).Create(new OtherTable { Identifier = 9 }, first.Scope);
        new CreationHandler<SurLaTable, Int32, Object>(first.GetEntities<SurLaTable, Int32>()).Create(new SurLaTable { Identifier = 1, Name = "First" }, first.Scope);
        new CreationHandler<SurLaTable, Int32, Object>(second.GetEntities<SurLaTable, Int32>()).Create(new SurLaTable { Identifier = 1, Name = "Second" }, second.Scope);

        second.SaveChanges();

        Assert.Throws<CreationException<SurLaTable>>(() => first.SaveChanges());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(store[1].Name, Is.EqualTo("Second"));
            Assert.That(others, Is.Empty);
        }
    }

    [Test]
    public void GetEntities_AfterDispose_ThrowsObjectDisposedException()
    {
        var uow = new UnitOfWork<Object>(CreateRegistry(new ConcurrentDictionary<Int32, SurLaTable>()));

        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => uow.GetEntities<SurLaTable, Int32>());
    }

    [Test]
    public void SaveChanges_AfterDispose_ThrowsObjectDisposedException()
    {
        var uow = new UnitOfWork<Object>(CreateRegistry(new ConcurrentDictionary<Int32, SurLaTable>()));

        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => uow.SaveChanges());
    }

    [Test]
    public void Constructor_WithInterfaceScope_UsesGivenScope()
    {
        var scope = new CustomScope("given");
        var uow = new UnitOfWork<ICustomScope>(new Dictionary<Type, IDictionary>(), scope);

        Assert.That(uow.Scope, Is.SameAs(scope));
    }

    [Test]
    public void Constructor_WithScopeThatCannotBeCreated_ThrowsMissingMethodException()
    {
        Assert.Throws<MissingMethodException>(() => _ = new UnitOfWork<ICustomScope>(new Dictionary<Type, IDictionary>()));
    }

    [Test]
    public void SaveChanges_WhileReading_NeverHidesUnchangedEntities()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>(Enumerable.Range(1, 500).Select(t => new KeyValuePair<Int32, SurLaTable>(t, new SurLaTable { Identifier = t })));
        var uow = new UnitOfWork<Object>(CreateRegistry(store));
        var entities = uow.GetEntities<SurLaTable, Int32>();
        var missing = 0;
        var isSaving = true;
        var reader = Task.Run(() =>
        {
            while (Volatile.Read(ref isSaving))
                if (! entities.ContainsKey(500))
                    Interlocked.Increment(ref missing);
        });

        for (var i = 0; i < 200; i++)
            uow.SaveChanges();

        Volatile.Write(ref isSaving, false);
        reader.Wait();

        Assert.That(missing, Is.Zero);
    }

    [Test]
    public void SaveChanges_WhenAnotherUnitOfWorkDeleted_RemovesStagedEntity()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1 }, [2] = new SurLaTable { Identifier = 2 } };
        var uow = new UnitOfWork<Object>(CreateRegistry(store));
        var entities = uow.GetEntities<SurLaTable, Int32>();

        store.TryRemove(1, out _);
        uow.SaveChanges();

        Assert.That(entities.Keys, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void SaveChanges_WhenUnitsHaveTheirOwnMaps_OnlyFirstCreationIsSaved()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable>();
        var units = Enumerable.Range(0, 16).Select(t => new UnitOfWork<Object>(CreateRegistry(store))).ToList();
        var failures = 0;

        foreach (var unit in units)
            unit.GetEntities<SurLaTable, Int32>().TryAdd(1, new SurLaTable { Identifier = 1 });

        Parallel.ForEach(units, t =>
        {
            try
            {
                t.SaveChanges();
            }
            catch (CreationException<SurLaTable>)
            {
                Interlocked.Increment(ref failures);
            }
        });

        Assert.That(failures, Is.EqualTo(15));
    }

    [Test]
    public void SaveChanges_WhenUnitsStageTypesInDifferentOrder_DoesNotDeadlock()
    {
        var registry = new Dictionary<Type, IDictionary> { { typeof(OtherTable), new ConcurrentDictionary<Int32, OtherTable>() }, { typeof(SurLaTable), new ConcurrentDictionary<Int32, SurLaTable>() } };
        var first = Task.Run(() => Save(t => t.GetEntities<OtherTable, Int32>(), t => t.GetEntities<SurLaTable, Int32>()));
        var second = Task.Run(() => Save(t => t.GetEntities<SurLaTable, Int32>(), t => t.GetEntities<OtherTable, Int32>()));

        var completed = Task.WhenAll(first, second).Wait(TimeSpan.FromSeconds(30));

        Assert.That(completed, Is.True);

        void Save(params Action<UnitOfWork<Object>>[] stages)
        {
            for (var i = 0; i < 2000; i++)
            {
                using var uow = new UnitOfWork<Object>(registry);

                foreach (var stage in stages)
                    stage(uow);

                uow.SaveChanges();
            }
        }
    }

    [Test]
    public void SaveChanges_WhenRevisedEntityWasDeleted_ThrowsRevisionExceptionAndAppliesNothing()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1 } };
        var registry = CreateRegistry(store);
        using var first = new UnitOfWork<Object>(registry);
        using var second = new UnitOfWork<Object>(registry);

        new RevisionHandler<SurLaTable, Int32, Object>(first.GetEntities<SurLaTable, Int32>()).Revise(new SurLaTable { Identifier = 1, Name = "Revised" }, first.Scope);
        new CreationHandler<SurLaTable, Int32, Object>(first.GetEntities<SurLaTable, Int32>()).Create(new SurLaTable { Identifier = 2 }, first.Scope);
        new PhysicalDeletionHandler<SurLaTable, Int32, Object>(second.GetEntities<SurLaTable, Int32>()).Delete(new SurLaTable { Identifier = 1 }, second.Scope);

        second.SaveChanges();

        Assert.Throws<RevisionException<SurLaTable, Int32>>(() => first.SaveChanges());
        Assert.That(store, Is.Empty);
    }

    [Test]
    public void SaveChanges_WhenUnrevisedOrDeletedEntityWasDeleted_DoesNotThrow()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1 }, [2] = new SurLaTable { Identifier = 2 } };
        using var uow = new UnitOfWork<Object>(CreateRegistry(store));

        new PhysicalDeletionHandler<SurLaTable, Int32, Object>(uow.GetEntities<SurLaTable, Int32>()).Delete(new SurLaTable { Identifier = 1 }, uow.Scope);

        store.Clear();

        Assert.DoesNotThrow(uow.SaveChanges);
        Assert.That(store, Is.Empty);
    }

    [Test]
    public void Handlers_AfterDispose_ThrowObjectDisposedException()
    {
        var store = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1 } };
        var uow = new UnitOfWork<Object>(CreateRegistry(store));
        var entities = uow.GetEntities<SurLaTable, Int32>();
        var scope = uow.Scope;

        uow.Dispose();
        uow.Dispose();

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ObjectDisposedException>(() => new CreationHandler<SurLaTable, Int32, Object>(entities).Create(new SurLaTable { Identifier = 2 }, scope));
            Assert.Throws<ObjectDisposedException>(() => new PhysicalDeletionHandler<SurLaTable, Int32, Object>(entities).Delete(new SurLaTable { Identifier = 1 }, scope));
            Assert.Throws<ObjectDisposedException>(() => new RetrievalHandler<SurLaTable, Int32, Object>(entities).Get(1, scope));
            Assert.Throws<ObjectDisposedException>(() => new RevisionHandler<SurLaTable, Int32, Object>(entities).Revise(new SurLaTable { Identifier = 1 }, scope));
        }
    }

    [Test]
    public void GetEntities_WhenStoreHasComparer_UsesIt()
    {
        var store = new ConcurrentDictionary<String, NamedTable>(StringComparer.OrdinalIgnoreCase) { ["a"] = new NamedTable { Identifier = "a" } };
        using var uow = new UnitOfWork<Object>(new Dictionary<Type, IDictionary> { { typeof(NamedTable), store } });

        Assert.That(uow.GetEntities<NamedTable, String>().ContainsKey("A"), Is.True);
    }

    private static Dictionary<Type, IDictionary> CreateRegistry(ConcurrentDictionary<Int32, SurLaTable> store)
    {
        return new Dictionary<Type, IDictionary> { { typeof(SurLaTable), store } };
    }

    private sealed record CustomScope(String Name) : ICustomScope;

    private interface ICustomScope
    {
        String Name { get; }
    }

    public record NamedTable : DomainEntityBase<String>;

    public record OtherTable : DomainEntityBase<Int32>, ICreationMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public record SurLaTable : DomainEntityBase<Int32>, ICreationMoment, IRevisionMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String Name { get; set; } = String.Empty;
    }
}
