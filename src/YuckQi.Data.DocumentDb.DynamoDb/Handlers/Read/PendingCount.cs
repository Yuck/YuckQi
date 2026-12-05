using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;

internal sealed class PendingCount(IReadOnlyCollection<FilterCriteria> parameters, Int32 count)
{
    public Int32 Count { get; } = count;

    public Boolean IsFor(IReadOnlyCollection<FilterCriteria> criteria)
    {
        return ReferenceEquals(parameters, criteria);
    }
}
