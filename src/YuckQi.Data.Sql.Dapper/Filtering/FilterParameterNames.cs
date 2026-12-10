namespace YuckQi.Data.Sql.Dapper.Filtering;

public sealed class FilterParameterNames
{
    public String ForCriterion(Int32 criterionIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(criterionIndex);

        return $"p{criterionIndex}";
    }

    public String ForElement(Int32 criterionIndex, Int32 elementIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(criterionIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(elementIndex);

        return $"p{criterionIndex}_{elementIndex}";
    }
}
