using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Handlers.Read;

public class RetrievalHandlerKeyTests
{
    private static readonly Guid Code = Guid.Parse("8c1f5a4e-2d3b-4c6a-9e7f-0a1b2c3d4e5f");

    [Test]
    public void Get_WithWiderIdentifier_FindsRecord()
    {
        using var context = CreateContext();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(CreateHandler<Int64, ManualKeyRecord>(5).Get(5, context), Is.Not.Null);
            Assert.That(CreateHandler<Int16, ManualKeyRecord>(5).Get(5, context), Is.Not.Null);
            Assert.That(CreateHandler<String, ManualKeyRecord>("5").Get("5", context), Is.Not.Null);
        }
    }

    [Test]
    public async Task GetAsync_WithValueObjectIdentifier_FindsRecord()
    {
        await using var context = CreateContext();

        var result = await CreateHandler<TagKey, TagRecord>(new TagKey(Code)).Get(new TagKey(Code), context, CancellationToken.None);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void Get_WithStringForGuidKey_FindsRecord()
    {
        using var context = CreateContext();

        Assert.That(CreateHandler<String, TagRecord>("tag").Get(Code.ToString("N"), context), Is.Not.Null);
    }

    [Test]
    public void Get_WithEnumValueObject_FindsEnumAndNumericKeys()
    {
        using var context = CreateContext();
        var key = new StateKey(ShipmentState.Shipped);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(CreateHandler<StateKey, StateRecord>(key).Get(key, context), Is.Not.Null);
            Assert.That(CreateHandler<StateKey, ManualKeyRecord>(key).Get(key, context), Is.Not.Null);
            Assert.That(CreateHandler<Int32, StateRecord>(1).Get((Int32) ShipmentState.Shipped, context), Is.Not.Null);
        }
    }

    [Test]
    public void Get_WithCompositeIdentifier_FindsRecordByPropertyName()
    {
        using var context = CreateContext();
        var handler = CreateHandler<LineKey, LineRecord>(new LineKey(1, new TagKey(Code)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Get(new LineKey(1, new TagKey(Code)), context), Is.Not.Null);
            Assert.That(handler.Get(new LineKey(2, new TagKey(Code)), context), Is.Null);
        }
    }

    [Test]
    public void Get_WithIdentifierMissingCompositeComponent_ThrowsInvalidOperationException()
    {
        using var context = CreateContext();

        var exception = Assert.Throws<InvalidOperationException>(() => CreateHandler<TagKey, LineRecord>(new TagKey(Code)).Get(new TagKey(Code), context));

        Assert.That(exception?.Message, Does.Contain(nameof(TagKey)).And.Contain(nameof(LineRecord.OrderId)));
    }

    [TestCase("abc")]
    [TestCase("99999999999")]
    public void Get_WithIdentifierThatCannotBeConverted_ThrowsInvalidOperationException(String identifier)
    {
        using var context = CreateContext();

        var exception = Assert.Throws<InvalidOperationException>(() => CreateHandler<String, ManualKeyRecord>(identifier).Get(identifier, context));

        Assert.That(exception?.Message, Does.Contain(nameof(ManualKeyRecord)).And.Contain(identifier));
    }

    [Test]
    public void Get_WithFractionForIntegerKey_ThrowsInvalidOperationException()
    {
        using var context = CreateContext();

        Assert.Throws<InvalidOperationException>(() => CreateHandler<Decimal, ManualKeyRecord>(5).Get(4.6m, context));
    }

    private static TestDbContext CreateContext()
    {
        var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase($"{Guid.NewGuid()}").Options);

        context.Lines.Add(new LineRecord { Number = 1, OrderId = Code });
        context.ManualKey.Add(new ManualKeyRecord { Id = 5 });
        context.ManualKey.Add(new ManualKeyRecord { Id = (Int32) ShipmentState.Shipped });
        context.States.Add(new StateRecord { Id = ShipmentState.Shipped });
        context.Tags.Add(new TagRecord { Id = Code });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        return context;
    }

    private static RetrievalHandler<KeyedEntity<TIdentifier>, TIdentifier, TestDbContext, TRecord> CreateHandler<TIdentifier, TRecord>(TIdentifier identifier) where TIdentifier : IEquatable<TIdentifier> where TRecord : class
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<KeyedEntity<TIdentifier>>(It.IsAny<Object>())).Returns(new KeyedEntity<TIdentifier> { Identifier = identifier });

        return new RetrievalHandler<KeyedEntity<TIdentifier>, TIdentifier, TestDbContext, TRecord>(mapper.Object);
    }
}
