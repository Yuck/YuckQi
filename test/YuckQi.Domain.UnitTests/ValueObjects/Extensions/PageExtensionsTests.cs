using NUnit.Framework;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;

namespace YuckQi.Domain.UnitTests.ValueObjects.Extensions;

public class PageExtensionsTests
{
    [TestCase(1, 10, 0)]
    [TestCase(2, 10, 10)]
    [TestCase(3, 25, 50)]
    [TestCase(214748365, 10, 2147483640)]
    [TestCase(2, Int32.MaxValue, Int32.MaxValue)]
    [TestCase(Int32.MaxValue, 1, Int32.MaxValue - 1)]
    public void GetOffset_ReturnsItemsBeforePage(Int32 pageNumber, Int32 pageSize, Int32 offset)
    {
        var page = new Page(pageNumber, pageSize);

        Assert.That(page.GetOffset(), Is.EqualTo(offset));
    }

    [TestCase(0, 10)]
    [TestCase(1, 0)]
    [TestCase(Int32.MaxValue, 10)]
    public void GetOffset_WithInvalidPage_ThrowsArgumentOutOfRangeException(Int32 pageNumber, Int32 pageSize)
    {
        var page = new Page(pageNumber, pageSize);

        Assert.Throws<ArgumentOutOfRangeException>(() => page.GetOffset());
    }

    [Test]
    public void GetOffset_WithNullPage_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PageExtensions.GetOffset(null!));
    }

    [Test]
    public void ThrowIfInvalid_WithCustomPage_ChecksSameRules()
    {
        var page = new CustomPage(0, 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => page.ThrowIfInvalid());
    }

    [TestCase(0, 10, "page.PageNumber")]
    [TestCase(-1, 10, "page.PageNumber")]
    [TestCase(Int32.MinValue, 10, "page.PageNumber")]
    [TestCase(1, 0, "page.PageSize")]
    [TestCase(1, -1, "page.PageSize")]
    [TestCase(1, Int32.MinValue, "page.PageSize")]
    [TestCase(Int32.MaxValue, 10, "page")]
    [TestCase(214748366, 10, "page")]
    [TestCase(3, Int32.MaxValue, "page")]
    [TestCase(Int32.MaxValue, Int32.MaxValue, "page")]
    public void ThrowIfInvalid_WithInvalidPage_ThrowsArgumentOutOfRangeException(Int32 pageNumber, Int32 pageSize, String paramName)
    {
        var page = new Page(pageNumber, pageSize);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => page.ThrowIfInvalid());

        Assert.That(exception.ParamName, Is.EqualTo(paramName));
    }

    [Test]
    public void ThrowIfInvalid_WithNullPage_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PageExtensions.ThrowIfInvalid(null!));
    }

    [Test]
    public void ThrowIfInvalid_WithPageChangedByWith_ChecksResult()
    {
        var page = new Page(5000, 10) with { PageSize = 1_000_000, PageNumber = 1 };

        Assert.DoesNotThrow(() => page.ThrowIfInvalid());
    }

    [TestCase(1, 10)]
    [TestCase(214748365, 10)]
    [TestCase(2, Int32.MaxValue)]
    [TestCase(Int32.MaxValue, 1)]
    public void ThrowIfInvalid_WithValidPage_DoesNotThrow(Int32 pageNumber, Int32 pageSize)
    {
        var page = new Page(pageNumber, pageSize);

        Assert.DoesNotThrow(() => page.ThrowIfInvalid());
    }

    private record CustomPage(Int32 PageNumber, Int32 PageSize) : IPage;
}
