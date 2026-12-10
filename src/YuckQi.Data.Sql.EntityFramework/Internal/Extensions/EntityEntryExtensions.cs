using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace YuckQi.Data.Sql.EntityFramework.Internal.Extensions;

internal static class EntityEntryExtensions
{
    public static Object ToUntrackedCopy(this EntityEntry entry, Dictionary<Object, Object> copies)
    {
        if (copies.TryGetValue(entry.Entity, out var existing))
            return existing;

        var copy = entry.CurrentValues.ToObject();

        copies.Add(entry.Entity, copy);

        foreach (var reference in entry.References)
            if (reference.CurrentValue is { } value)
                SetMember(reference.Metadata, copy, reference.TargetEntry is { } target ? ToUntrackedCopy(target, copies) : value);

        foreach (var collection in entry.Collections)
            CopyCollection(entry.Context, collection, copy, copies);

        return copy;
    }

    private static void CopyCollection(DbContext context, CollectionEntry collection, Object copy, Dictionary<Object, Object> copies)
    {
        if (collection.CurrentValue is null)
            return;

        var accessor = collection.Metadata.GetCollectionAccessor() ?? throw new InvalidOperationException($"The collection '{collection.Metadata.Name}' cannot be copied.");

        accessor.GetOrCreate(copy, true);

        foreach (var item in collection.CurrentValue)
            accessor.Add(copy, CopyItem(context, item, copies), true);
    }

    private static Object CopyItem(DbContext context, Object item, Dictionary<Object, Object> copies)
    {
        var entry = context.Entry(item);

        return entry.State == EntityState.Detached ? item : ToUntrackedCopy(entry, copies);
    }

    private static void SetMember(INavigationBase navigation, Object target, Object value)
    {
        if (navigation.PropertyInfo is { } property && property.GetSetMethod(true) is not null)
            property.SetValue(target, value);
        else if (navigation.FieldInfo is { } field)
            field.SetValue(target, value);
        else
            throw new InvalidOperationException($"The navigation '{navigation.Name}' cannot be set.");
    }
}
