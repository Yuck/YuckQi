using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class TemporaryKeyGenerator : ValueGenerator<Int32>
{
    private Int32 _current = Int32.MinValue + 1000;

    public override Boolean GeneratesTemporaryValues => true;

    public override Int32 Next(EntityEntry entry)
    {
        return Interlocked.Increment(ref _current);
    }
}
