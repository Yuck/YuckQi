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

    public static TRecord? ToUntracked<TRecord>(this DbContext context, TRecord? record) where TRecord : class
    {
        return ToUntracked(context, record, new Dictionary<Object, Object>(ReferenceEqualityComparer.Instance));
    }

    public static List<TRecord> ToUntracked<TRecord>(this DbContext context, List<TRecord> records) where TRecord : class
    {
        var copies = new Dictionary<Object, Object>(ReferenceEqualityComparer.Instance);

        return records.Select(t => ToUntracked(context, t, copies) ?? t).ToList();
    }

    private static Boolean HasKey<TRecord>(this DbContext context)
    {
        return context.Model.FindEntityType(typeof(TRecord))?.FindPrimaryKey() is not null;
    }

    private static Boolean IsDeleted<TRecord>(this DbContext context, TRecord record) where TRecord : class
    {
        return context.Entry(record).State == EntityState.Deleted;
    }

    private static TRecord? ToUntracked<TRecord>(DbContext context, TRecord? record, Dictionary<Object, Object> copies) where TRecord : class
    {
        if (record is null || ! context.HasKey<TRecord>())
            return record;

        var entry = context.Entry(record);

        return entry.State == EntityState.Detached ? record : (TRecord) entry.ToUntrackedCopy(copies);
    }
}
