using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Filtering;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Filtering;

public class FilterParameterNamesTests
{
    [Test]
    public void ForCriterion_ReturnsPositionalName()
    {
        Assert.That(new FilterParameterNames().ForCriterion(3), Is.EqualTo("p3"));
    }

    [Test]
    public void ForCriterion_WithNegativeIndex_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FilterParameterNames().ForCriterion(-1));
    }

    [Test]
    public void ForElement_ReturnsPositionalName()
    {
        Assert.That(new FilterParameterNames().ForElement(1, 2), Is.EqualTo("p1_2"));
    }

    [TestCase(-1, 0)]
    [TestCase(0, -1)]
    public void ForElement_WithNegativeIndex_ThrowsArgumentOutOfRangeException(Int32 criterionIndex, Int32 elementIndex)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FilterParameterNames().ForElement(criterionIndex, elementIndex));
    }
}
