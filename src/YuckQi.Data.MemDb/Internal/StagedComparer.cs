using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Data.MemDb.Internal;

internal sealed class StagedComparer<TIdentifier>(IEqualityComparer<TIdentifier> comparer) : IEqualityComparer<TIdentifier>, IDisposable
{
    private volatile Boolean _isDisposed;

    public void Dispose()
    {
        _isDisposed = true;
    }

    public Boolean Equals(TIdentifier? x, TIdentifier? y)
    {
        return comparer.Equals(x, y);
    }

    public Int32 GetHashCode([DisallowNull] TIdentifier obj)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, typeof(UnitOfWork));

        return comparer.GetHashCode(obj);
    }
}
