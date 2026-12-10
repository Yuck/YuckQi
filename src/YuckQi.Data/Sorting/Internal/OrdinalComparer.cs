namespace YuckQi.Data.Sorting.Internal;

internal sealed class OrdinalComparer : IComparer<Object>
{
    public Int32 Compare(Object? x, Object? y)
    {
        if (x is String left && y is String right)
            return String.CompareOrdinal(left, right);

        return Comparer<Object>.Default.Compare(x, y);
    }
}
