using Microsoft.EntityFrameworkCore;

namespace YuckQi.Data.Sql.EntityFramework.Internal.Extensions;

internal static class DbContextExtensions
{
    public static TRecord? ExceptDeleted<TRecord>(this DbContext context, TRecord? record) where TRecord : class
    {
        return record is not null && context.HasKey<TRecord>() && context.IsDeleted(record) ? null : record;
    }

    public static List<TRecord> ExceptDeleted<TRecord>(this DbContext context, List<TRecord> records) where TRecord : class
    {
        if (context.HasKey<TRecord>())
            records.RemoveAll(context.IsDeleted);

        return records;
    }

    private static Boolean HasKey<TRecord>(this DbContext context)
    {
        return context.Model.FindEntityType(typeof(TRecord))?.FindPrimaryKey() is not null;
    }

    private static Boolean IsDeleted<TRecord>(this DbContext context, TRecord record) where TRecord : class
    {
        return context.Entry(record).State == EntityState.Deleted;
    }
}
