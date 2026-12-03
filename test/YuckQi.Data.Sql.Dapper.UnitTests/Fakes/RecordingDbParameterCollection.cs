using System.Collections;
using System.Data.Common;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public sealed class RecordingDbParameterCollection : DbParameterCollection
{
    private readonly List<DbParameter> _items = [];

    public override Int32 Count => _items.Count;

    public override Object SyncRoot { get; } = new();

    public override Int32 Add(Object value)
    {
        _items.Add((DbParameter) value);

        return _items.Count - 1;
    }

    public override void AddRange(Array values)
    {
        foreach (var value in values)
            Add(value);
    }

    public override void Clear()
    {
        _items.Clear();
    }

    public override Boolean Contains(Object value)
    {
        return _items.Contains((DbParameter) value);
    }

    public override Boolean Contains(String value)
    {
        return IndexOf(value) >= 0;
    }

    public override void CopyTo(Array array, Int32 index)
    {
        ((ICollection) _items).CopyTo(array, index);
    }

    public override IEnumerator GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    public override Int32 IndexOf(Object value)
    {
        return _items.IndexOf((DbParameter) value);
    }

    public override Int32 IndexOf(String parameterName)
    {
        return _items.FindIndex(t => t.ParameterName == parameterName);
    }

    public override void Insert(Int32 index, Object value)
    {
        _items.Insert(index, (DbParameter) value);
    }

    public override void Remove(Object value)
    {
        _items.Remove((DbParameter) value);
    }

    public override void RemoveAt(Int32 index)
    {
        _items.RemoveAt(index);
    }

    public override void RemoveAt(String parameterName)
    {
        _items.RemoveAt(IndexOf(parameterName));
    }

    public DbParameter[] ToArray()
    {
        return [.. _items];
    }

    protected override DbParameter GetParameter(Int32 index)
    {
        return _items[index];
    }

    protected override DbParameter GetParameter(String parameterName)
    {
        return _items[IndexOf(parameterName)];
    }

    protected override void SetParameter(Int32 index, DbParameter value)
    {
        _items[index] = value;
    }

    protected override void SetParameter(String parameterName, DbParameter value)
    {
        _items[IndexOf(parameterName)] = value;
    }
}
