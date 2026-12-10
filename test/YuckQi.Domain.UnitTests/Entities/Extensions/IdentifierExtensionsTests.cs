using NUnit.Framework;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.Entities.Extensions;

namespace YuckQi.Domain.UnitTests.Entities.Extensions;

public class IdentifierExtensionsTests
{
    [Test]
    public void IsSet_WithDefaultGuid_IsFalse()
    {
        Assert.That(Guid.Empty.IsSet(), Is.False);
    }

    [Test]
    public void IsSet_WithDefaultInt32_IsFalse()
    {
        Assert.That(0.IsSet(), Is.False);
    }

    [Test]
    public void IsSet_WithEmptyString_IsFalse()
    {
        Assert.That(String.Empty.IsSet(), Is.False);
    }

    [Test]
    public void IsSet_WithGuid_IsTrue()
    {
        Assert.That(Guid.NewGuid().IsSet(), Is.True);
    }

    [Test]
    public void IsSet_WithInt32_IsTrue()
    {
        Assert.That(42.IsSet(), Is.True);
    }

    [Test]
    public void IsSet_WithNegativeInt32_IsTrue()
    {
        Assert.That((-1).IsSet(), Is.True);
    }

    [Test]
    public void IsSet_WithNullString_IsFalse()
    {
        String? identifier = null;

        Assert.That(identifier.IsSet(), Is.False);
    }

    [Test]
    public void IsSet_WithString_IsTrue()
    {
        Assert.That("ABC".IsSet(), Is.True);
    }

    [Test]
    public void IsSet_WithUnsetValueObject_IsFalse()
    {
        Assert.That(new Key(Guid.Empty).IsSet(), Is.False);
    }

    [Test]
    public void IsSet_WithValueObject_IsTrue()
    {
        Assert.That(new Key(Guid.NewGuid()).IsSet(), Is.True);
    }

    [Test]
    public void IsSet_WithIdentifierClass_UsesHasValue()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new IdentifierClass(Guid.Empty).IsSet(), Is.False);
            Assert.That(new IdentifierClass(Guid.NewGuid()).IsSet(), Is.True);
            Assert.That(default(IdentifierClass).IsSet(), Is.False);
        }
    }

    [Test]
    public void IsSet_WithIdentifierStruct_UsesHasValue()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(default(IdentifierStruct).IsSet(), Is.False);
            Assert.That(new IdentifierStruct(-1).IsSet(), Is.False);
            Assert.That(new IdentifierStruct(1).IsSet(), Is.True);
        }
    }

    private sealed record IdentifierClass(Guid Value) : IIdentifier
    {
        Boolean IIdentifier.HasValue => Value != Guid.Empty;
    }

    private readonly record struct IdentifierStruct(Int32 Value) : IIdentifier
    {
        Boolean IIdentifier.HasValue => Value > 0;
    }

    private readonly record struct Key(Guid Value);
}
