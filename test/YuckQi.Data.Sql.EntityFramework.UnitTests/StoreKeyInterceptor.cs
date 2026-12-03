using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class StoreKeyInterceptor(Int32 firstKey) : SaveChangesInterceptor
{
    private Int32 _nextKey = firstKey;

    public override InterceptionResult<Int32> SavingChanges(DbContextEventData eventData, InterceptionResult<Int32> result)
    {
        AssignKeys(eventData.Context);

        return result;
    }

    public override ValueTask<InterceptionResult<Int32>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<Int32> result, CancellationToken cancellationToken = default)
    {
        AssignKeys(eventData.Context);

        return ValueTask.FromResult(result);
    }

    private void AssignKeys(DbContext? context)
    {
        if (context is null)
            return;

        var keys = context.ChangeTracker.Entries().SelectMany(t => t.Properties).Where(t => t.IsTemporary && t.Metadata.IsPrimaryKey() && ! t.Metadata.IsForeignKey()).ToList();

        foreach (var key in keys)
        {
            key.CurrentValue = _nextKey++;
            key.IsTemporary = false;
        }
    }
}
