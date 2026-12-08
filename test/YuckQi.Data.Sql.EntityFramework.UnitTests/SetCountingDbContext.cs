using Microsoft.EntityFrameworkCore;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class SetCountingDbContext(DbContextOptions<TestDbContext> options) : TestDbContext(options)
{
    public Int32 SetCount { get; private set; }

    public override DbSet<TEntity> Set<TEntity>()
    {
        SetCount++;

        return base.Set<TEntity>();
    }
}
