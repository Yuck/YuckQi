using NUnit.Framework;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.UnitTests.Handlers.Write;

public class RevisionHandlerBaseTests
{
    [Test]
    public void Revise_Batch_WritesEachEntityOnceWithoutEnumeration()
    {
        var handler = new CountingRevisionHandler();
        var entities = new[] { new SurLaTable { Identifier = 1 }, new SurLaTable { Identifier = 2 } };

        handler.Revise(entities, new Object());

        Assert.That(handler.Calls, Is.EqualTo(2));
    }

    [Test]
    public void Revise_Batch_WritesEachEntityOnceWhenEnumeratedRepeatedly()
    {
        var handler = new CountingRevisionHandler();
        var entities = new[] { new SurLaTable { Identifier = 1 }, new SurLaTable { Identifier = 2 } };

        var revised = handler.Revise(entities, new Object());
        var first = revised.ToList();
        var second = revised.ToList();

        Assert.That(handler.Calls, Is.EqualTo(2));
        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public async Task Revise_Async_Batch_WritesEntitiesSequentially()
    {
        var handler = new CountingRevisionHandler();
        var entities = new[] { new SurLaTable { Identifier = 1 }, new SurLaTable { Identifier = 2 }, new SurLaTable { Identifier = 3 } };

        var revised = (await handler.Revise(entities, new Object(), CancellationToken.None)).ToList();

        Assert.That(handler.Calls, Is.EqualTo(3));
        Assert.That(handler.MaximumConcurrency, Is.EqualTo(1));
        Assert.That(revised.Select(entity => entity.Identifier), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Revise_Batch_WhenScopeIsNull_ThrowsArgumentNullException()
    {
        var handler = new CountingRevisionHandler();
        var entities = new[] { new SurLaTable { Identifier = 1 } };

        Assert.Throws<ArgumentNullException>(() => handler.Revise(entities, null));
        Assert.That(handler.Calls, Is.Zero);
    }

    [Test]
    public void Revise_WhenRevisionMomentUnset_ThrowsArgumentExceptionWithoutWriting()
    {
        var handler = new CountingRevisionHandler();
        var entity = new SurLaTable { Identifier = 1, RevisionMoment = default };

        var exception = Assert.Throws<ArgumentException>(() => handler.Revise(entity, new Object()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception.Message, Does.Contain(nameof(IRevisionMoment.RevisionMoment)).And.Contain(nameof(SurLaTable)).And.Contain(nameof(RevisionOptions.RevisionMomentAssignment)));
            Assert.That(handler.Calls, Is.Zero);
        }
    }

    [Test]
    public async Task Revise_Async_WhenRevisionMomentUnset_ThrowsArgumentExceptionWithoutWriting()
    {
        var handler = new CountingRevisionHandler();
        var entity = new SurLaTable { Identifier = 1, RevisionMoment = default };

        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.Revise(entity, new Object(), CancellationToken.None));
        Assert.That(handler.Calls, Is.Zero);
    }

    [Test]
    public void Revise_WhenRevisionMomentIsMinValueWithNegativeOffset_ThrowsArgumentException()
    {
        var handler = new CountingRevisionHandler();
        var entity = new SurLaTable { Identifier = 1, RevisionMoment = new DateTimeOffset(DateTime.MinValue, TimeSpan.FromHours(-12)) };

        Assert.Throws<ArgumentException>(() => handler.Revise(entity, new Object()));
        Assert.That(handler.Calls, Is.Zero);
    }

    [Test]
    public void Revise_WhenRevisionMomentUnsetWithAutoAssignment_AssignsRevisionMoment()
    {
        var before = DateTimeOffset.UtcNow;
        var handler = new CountingRevisionHandler(new RevisionOptions(PropertyHandling.Auto));
        var entity = new SurLaTable { Identifier = 1, RevisionMoment = default };

        var revised = handler.Revise(entity, new Object());

        Assert.That(revised.RevisionMoment, Is.GreaterThanOrEqualTo(before));
    }

    [Test]
    public void Revise_WhenRevisionMomentSet_PreservesRevisionMoment()
    {
        var moment = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);
        var handler = new CountingRevisionHandler();
        var entity = new SurLaTable { Identifier = 1, RevisionMoment = moment };

        var revised = handler.Revise(entity, new Object());

        Assert.That(revised.RevisionMoment, Is.EqualTo(moment));
    }

    [Test]
    public async Task Revise_WithNullEntity_ThrowsArgumentNullException()
    {
        var handler = new CountingRevisionHandler();
        var entity = default(SurLaTable)!;
        var entities = default(IEnumerable<SurLaTable>)!;

        Assert.Throws<ArgumentNullException>(() => handler.Revise(entity, new Object()));
        Assert.Throws<ArgumentNullException>(() => handler.Revise(entities, new Object()));
        Assert.Throws<ArgumentNullException>(() => handler.Revise([entity], new Object()));
        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.Revise(entity, new Object(), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.Revise(entities, new Object(), CancellationToken.None));
    }

    private class CountingRevisionHandler(RevisionOptions? options = null) : RevisionHandlerBase<SurLaTable, Int32, Object>(options)
    {
        private Int32 _concurrency;

        public Int32 Calls { get; private set; }

        public Int32 MaximumConcurrency { get; private set; }

        protected override Boolean DoRevise(SurLaTable entity, Object? scope)
        {
            Calls++;

            return true;
        }

        protected override async Task<Boolean> DoRevise(SurLaTable entity, Object? scope, CancellationToken cancellationToken)
        {
            _concurrency++;
            MaximumConcurrency = Math.Max(MaximumConcurrency, _concurrency);
            Calls++;

            await Task.Delay(10, cancellationToken);

            _concurrency--;

            return true;
        }
    }

    public record SurLaTable : DomainEntityBase<Int32>, IRevisionMoment
    {
        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
