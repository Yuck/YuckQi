using System.Collections.ObjectModel;
using System.Data;
using Dapper;

namespace YuckQi.Data.Sql.Dapper.Filtering;

public sealed class DbTypeMap(IEnumerable<KeyValuePair<Type, DbType>> dictionary) : ReadOnlyDictionary<Type, DbType>(new Dictionary<Type, DbType>(dictionary))
{
    public DbTypeMap With(Type type, DbType dbType)
    {
        ArgumentNullException.ThrowIfNull(type);

        var entries = new Dictionary<Type, DbType>(this) { [type] = dbType };

        return new DbTypeMap(entries);
    }

    internal void Add(DynamicParameters parameters, String name, Object? value)
    {
        if (value is null || ! TryGetValue(value.GetType(), out var dbType))
        {
            parameters.Add(name, value);

            return;
        }

        parameters.Add(name, ConvertToDbType(value, dbType), dbType);
    }

    internal void AddColumn(DynamicParameters parameters, String name, Type propertyType, Object? value)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (! TryGetValue(type, out var dbType) || ! RequiresConversion(type, dbType))
        {
            parameters.Add(name, value);

            return;
        }

        parameters.Add(name, value is null ? null : ConvertToDbType(value, dbType), dbType);
    }

    internal void AddOutput(DynamicParameters parameters, String name, Type valueType)
    {
        var dbType = TryGetValue(valueType, out var mapped) ? mapped : GetDefaultDbType(valueType);

        parameters.Add(name, dbType: dbType, direction: ParameterDirection.Output, size: GetOutputSize(dbType));
    }

    private static Object ConvertToDbType(Object value, DbType dbType)
    {
        return (value, dbType) switch
        {
            (Boolean boolean, DbType.Byte) => (Byte) (boolean ? 1 : 0),
            (Boolean boolean, DbType.Int16) => (Int16) (boolean ? 1 : 0),
            (Boolean boolean, DbType.Int32) => boolean ? 1 : 0,
            (Boolean boolean, DbType.Int64) => boolean ? 1L : 0L,
            (Boolean boolean, DbType.Decimal) => boolean ? 1M : 0M,
            (DateOnly date, DbType.Date or DbType.DateTime or DbType.DateTime2) => date.ToDateTime(TimeOnly.MinValue),
            (Guid guid, DbType.Binary) => guid.ToByteArray(),
            (TimeOnly time, DbType.Time) => time.ToTimeSpan(),
            _ => value
        };
    }

    private static DbType GetDefaultDbType(Type type)
    {
        if (type == typeof(Int16))
            return DbType.Int16;
        if (type == typeof(Int32))
            return DbType.Int32;
        if (type == typeof(Int64))
            return DbType.Int64;
        if (type == typeof(Guid))
            return DbType.Guid;
        if (type == typeof(String))
            return DbType.String;

        return DbType.Object;
    }

    private static Int32? GetOutputSize(DbType dbType)
    {
        return dbType switch
        {
            DbType.AnsiString or DbType.AnsiStringFixedLength or DbType.String or DbType.StringFixedLength => 4000,
            DbType.Binary => 2000,
            _ => null
        };
    }

    private static Boolean RequiresConversion(Type type, DbType dbType)
    {
        if (type == typeof(Boolean))
            return dbType is DbType.Byte or DbType.Int16 or DbType.Int32 or DbType.Int64 or DbType.Decimal;
        if (type == typeof(DateOnly))
            return dbType is DbType.Date or DbType.DateTime or DbType.DateTime2;
        if (type == typeof(Guid))
            return dbType is DbType.Binary;
        if (type == typeof(TimeOnly))
            return dbType is DbType.Time;

        return false;
    }
}
