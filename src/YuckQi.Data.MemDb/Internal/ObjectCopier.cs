using System.Collections.Concurrent;
using System.Reflection;

namespace YuckQi.Data.MemDb.Internal;

internal sealed class ObjectCopier
{
    private static readonly Func<Object, Object> CloneMethod = typeof(Object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)?.CreateDelegate<Func<Object, Object>>() ?? throw new MissingMethodException(nameof(Object), "MemberwiseClone");

    private static readonly ConcurrentDictionary<Type, FieldInfo[]> Fields = new();

    private static readonly ConcurrentDictionary<Type, Boolean> Shareable = new();

    private static readonly Type[] ShareableTypes = [typeof(String), typeof(Uri), typeof(Version), typeof(DBNull)];

    public T Copy<T>(T value)
    {
        if (value is null)
            return value;

        var copies = new Dictionary<Object, Object>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<Object>();
        var copy = CopyReference(value, copies, pending);

        while (pending.TryPop(out var instance))
            CopyMembers(instance, copies, pending);

        return (T) copy;
    }

    private static void CopyElements(Array array, Dictionary<Object, Object> copies, Stack<Object> pending)
    {
        var elementType = array.GetType().GetElementType();
        if (elementType is null || IsShareable(elementType))
            return;

        foreach (var index in GetIndices(array))
        {
            var item = array.GetValue(index);
            if (item is null)
                continue;

            array.SetValue(CopyValue(item, elementType, copies, pending), index);
        }
    }

    private static void CopyMembers(Object instance, Dictionary<Object, Object> copies, Stack<Object> pending)
    {
        if (instance is Array array)
        {
            CopyElements(array, copies, pending);

            return;
        }

        foreach (var field in GetFields(instance.GetType()))
        {
            var current = field.GetValue(instance);
            if (current is null)
                continue;

            field.SetValue(instance, CopyValue(current, field.FieldType, copies, pending));
        }
    }

    private static Object CopyReference(Object value, Dictionary<Object, Object> copies, Stack<Object> pending)
    {
        if (IsShareable(value.GetType()))
            return value;

        if (copies.TryGetValue(value, out var existing))
            return existing;

        var copy = CloneMethod(value);

        copies.Add(value, copy);
        pending.Push(copy);

        return copy;
    }

    private static Object CopyValue(Object value, Type declaredType, Dictionary<Object, Object> copies, Stack<Object> pending)
    {
        if (! declaredType.IsValueType)
            return CopyReference(value, copies, pending);

        CopyMembers(value, copies, pending);

        return value;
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
