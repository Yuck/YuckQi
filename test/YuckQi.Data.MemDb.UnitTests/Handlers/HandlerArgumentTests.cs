using System.Collections.Concurrent;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.MemDb.Handlers.Read;
using YuckQi.Data.MemDb.Handlers.Write;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.ValueObjects;

namespace YuckQi.Data.MemDb.UnitTests.Handlers;

public class HandlerArgumentTests
{
    [Test]
    public async Task AsyncOverloads_WithCanceledToken_ThrowWithoutChangingStore()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1, Name = "ABC" } };
        var retriever = new RetrievalHandler<SurLaTable, Int32, Object>(entities);
        var searcher = new SearchHandler<SurLaTable, Int32, Object>(entities);
        var filters = new[] { new FilterCriteria("Name", "ABC") };
        var sort = Array.Empty<SortCriteria>();
        var scope = new Object();
        var token = new CancellationToken(true);

        await Assert.ThrowsAsync<OperationCanceledException>(() => retriever.Get(1, scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => retriever.Get(filters, scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => retriever.GetList(scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => searcher.Search(filters, new Page(1, 10), sort, scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => new CreationHandler<SurLaTable, Int32, Object>(entities).Create(new SurLaTable { Identifier = 2 }, scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => new RevisionHandler<SurLaTable, Int32, Object>(entities).Revise(new SurLaTable { Identifier = 1, Name = "DEF" }, scope, token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => new PhysicalDeletionHandler<SurLaTable, Int32, Object>(entities).Delete(new SurLaTable { Identifier = 1 }, scope, token));

        Assert.That(entities.Values.Select(t => t.Name), Is.EqualTo(new[] { "ABC" }));
    }

    [Test]
    public void Constructors_WithNullStore_ThrowArgumentNullException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentNullException>(() => _ = new CreationHandler<SurLaTable, Int32, Object>(null!));
            Assert.Throws<ArgumentNullException>(() => _ = new PhysicalDeletionHandler<SurLaTable, Int32, Object>(null!));
            Assert.Throws<ArgumentNullException>(() => _ = new RetrievalHandler<SurLaTable, Int32, Object>(null!));
            Assert.Throws<ArgumentNullException>(() => _ = new RevisionHandler<SurLaTable, Int32, Object>(null!));
            Assert.Throws<ArgumentNullException>(() => _ = new SearchHandler<SurLaTable, Int32, Object>(null!));
        }
    }

    [Test]
    public void Delete_WithNullEntity_ThrowsArgumentNullException()
    {
        var handler = new PhysicalDeletionHandler<SurLaTable, Int32, Object>(new ConcurrentDictionary<Int32, SurLaTable>());

        Assert.Throws<ArgumentNullException>(() => handler.Delete(null!, new Object()));
    }

    [Test]
    public void GetList_WithCollectionContains_ReturnsMatches()
    {
        var entities = new ConcurrentDictionary<Int32, SurLaTable> { [1] = new SurLaTable { Identifier = 1 }, [2] = new SurLaTable { Identifier = 2 }, [3] = new SurLaTable { Identifier = 3 } };
        var identifiers = new List<Int32> { 1, 3 };

        var found = new RetrievalHandler<SurLaTable, Int32, Object>(entities).GetList(t => identifiers.Contains(t.Identifier), new Object());

        Assert.That(found.Select(t => t.Identifier), Is.EquivalentTo(new[] { 1, 3 }));
    }

    public record SurLaTable : DomainEntityBase<Int32>, ICreationMoment, IRevisionMoment
    {
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        public String Name { get; set; } = String.Empty;

        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
