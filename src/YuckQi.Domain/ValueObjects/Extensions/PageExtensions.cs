using YuckQi.Domain.ValueObjects.Abstract.Interfaces;

namespace YuckQi.Domain.ValueObjects.Extensions;

public static class PageExtensions
{
    public static Int32 GetOffset(this IPage page)
    {
        page.ThrowIfInvalid();

        return (page.PageNumber - 1) * page.PageSize;
    }

    public static void ThrowIfInvalid(this IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentOutOfRangeException.ThrowIfLessThan(page.PageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(page.PageSize, 1);

        if (page.PageNumber - 1 > Int32.MaxValue / page.PageSize)
            throw new ArgumentOutOfRangeException(nameof(page), page, $"Page {page.PageNumber} with a page size of {page.PageSize} starts past the largest supported offset ({Int32.MaxValue}).");
    }

    public static void ThrowIfInvalid(this IPage page, Int32 maximumPageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumPageSize, 1);

        page.ThrowIfInvalid();

        ArgumentOutOfRangeException.ThrowIfGreaterThan(page.PageSize, maximumPageSize);
    }
}
