using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace YuckQi.Data.Sql.EntityFramework.Internal.Extensions;

internal static class EntityEntryExtensions
{
    public static Object ToUntrackedCopy(this EntityEntry entry)
    {
        var copy = entry.CurrentValues.ToObject();

        foreach (var reference in entry.References.Where(t => IsOwned(t.Metadata)))
            if (reference.TargetEntry is { } target)
                SetMember(reference.Metadata, copy, ToUntrackedCopy(target));

        foreach (var collection in entry.Collections.Where(t => IsOwned(t.Metadata)))
            CopyCollection(entry, collection, copy);

        return copy;
    }

    private static void CopyCollection(EntityEntry entry, CollectionEntry collection, Object copy)
    {
        if (collection.CurrentValue is null)
            return;

        var accessor = collection.Metadata.GetCollectionAccessor() ?? throw new InvalidOperationException($"The owned collection '{collection.Metadata.Name}' cannot be copied.");

        accessor.GetOrCreate(copy, true);

        foreach (var item in collection.CurrentValue)
            accessor.Add(copy, ToUntrackedCopy(entry.Context.Entry(item)), true);
    }

    private static Boolean IsOwned(INavigationBase navigation)
    {
        return navigation is INavigation { ForeignKey.IsOwnership: true, IsOnDependent: false };
    }

    private static void SetMember(INavigationBase navigation, Object target, Object value)
    {
        if (navigation.PropertyInfo is { } property && property.GetSetMethod(true) is not null)
            property.SetValue(target, value);
        else if (navigation.FieldInfo is { } field)
            field.SetValue(target, value);
        else
            throw new InvalidOperationException($"The owned navigation '{navigation.Name}' cannot be set.");
    }
}
