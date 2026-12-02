using System.Collections.Concurrent;
using System.Reflection;

namespace YuckQi.Data.MemDb.Internal;

internal static class ObjectCopier
{
    private static readonly Func<Object, Object> CloneMethod = typeof(Object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)?.CreateDelegate<Func<Object, Object>>() ?? throw new MissingMethodException(nameof(Object), "MemberwiseClone");

    private static readonly ConcurrentDictionary<Type, FieldInfo[]> Fields = new();

    private static readonly ConcurrentDictionary<Type, Boolean> Shareable = new();

    private static readonly Type[] ShareableTypes = [typeof(String), typeof(Uri), typeof(Version), typeof(DBNull)];

    public static T Copy<T>(T value)
    {
        if (value is null)
            return value;

        return (T) Copy(value, new Dictionary<Object, Object>(ReferenceEqualityComparer.Instance));
    }

    private static Object Copy(Object value, Dictionary<Object, Object> copies)
    {
        var type = value.GetType();
        if (IsShareable(type))
            return value;

        if (copies.TryGetValue(value, out var existing))
            return existing;

        var copy = CloneMethod(value);

        copies.Add(value, copy);

        if (copy is Array array)
        {
            CopyElements(array, copies);

            return copy;
        }

        foreach (var field in GetFields(type))
        {
            var current = field.GetValue(copy);
            if (current is null)
                continue;

            field.SetValue(copy, Copy(current, copies));
        }

        return copy;
    }

    private static void CopyElements(Array array, Dictionary<Object, Object> copies)
    {
        var elementType = array.GetType().GetElementType();
        if (elementType is null || IsShareable(elementType))
            return;

        foreach (var index in GetIndices(array))
        {
            var item = array.GetValue(index);
            if (item is null)
                continue;

            array.SetValue(Copy(item, copies), index);
        }
    }

    private static FieldInfo[] GetFields(Type type)
    {
        return Fields.GetOrAdd(type, static t => [.. GetInstanceFields(t).Where(field => ! IsShareable(field.FieldType))]);
    }

    private static IEnumerable<Int32[]> GetIndices(Array array)
    {
        if (array.Length == 0)
            yield break;

        var index = new Int32[array.Rank];
        for (var dimension = 0; dimension < array.Rank; dimension++)
            index[dimension] = array.GetLowerBound(dimension);

        while (true)
        {
            yield return index;

            var dimension = array.Rank - 1;
            while (dimension >= 0 && index[dimension] == array.GetUpperBound(dimension))
            {
                index[dimension] = array.GetLowerBound(dimension);
                dimension--;
            }

            if (dimension < 0)
                yield break;

            index[dimension]++;
        }
    }

    private static IEnumerable<FieldInfo> GetInstanceFields(Type type)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        for (var current = type; current is not null; current = current.BaseType)
            foreach (var field in current.GetFields(flags))
                yield return field;
    }

    private static Boolean IsShareable(Type type)
    {
        return Shareable.GetOrAdd(type, static t => IsShareableType(t));
    }

    private static Boolean IsShareableType(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type.IsPointer)
            return true;

        if (ShareableTypes.Contains(type))
            return true;

        if (typeof(Delegate).IsAssignableFrom(type) || typeof(MemberInfo).IsAssignableFrom(type))
            return true;

        if (! type.IsValueType)
            return false;

        return GetInstanceFields(type).All(field => IsShareable(field.FieldType));
    }
}
