using System.Collections.ObjectModel;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using Dapper;

namespace YuckQi.Data.Sql.Dapper.Filtering;

public sealed class DbTypeMap(IEnumerable<KeyValuePair<Type, DbType>> dictionary) : ReadOnlyDictionary<Type, DbType>(new Dictionary<Type, DbType>(dictionary))
{
    public Boolean ConvertsOffsetsToUtc { get; init; } = dictionary is DbTypeMap { ConvertsOffsetsToUtc: true };

    public DbTypeMap With(Type type, DbType dbType)
    {
        ArgumentNullException.ThrowIfNull(type);

        var entries = new Dictionary<Type, DbType>(this) { [type] = dbType };

        return new DbTypeMap(entries) { ConvertsOffsetsToUtc = ConvertsOffsetsToUtc };
    }

    internal void Add(DynamicParameters parameters, String name, Object? value)
    {
        if (value is null || ! TryGetValue(value.GetType(), out var dbType))
        {
            parameters.Add(name, ConvertOffset(value));

            return;
        }

        parameters.Add(name, ConvertToDbType(ConvertOffset(value), dbType), dbType);
    }

    internal void AddColumn(DynamicParameters parameters, String name, Type propertyType, Object? value)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (! TryGetValue(type, out var dbType) || ! RequiresDbType(type, dbType))
        {
            parameters.Add(name, ConvertOffset(value));

            return;
        }

        parameters.Add(name, value is null ? null : ConvertToDbType(value, dbType), dbType);
    }

    internal void AddOutput(DynamicParameters parameters, String name, Type valueType)
    {
        var dbType = TryGetValue(valueType, out var mapped) ? mapped : GetDefaultDbType(valueType);

        parameters.Add(name, dbType: dbType, direction: ParameterDirection.Output, size: GetOutputSize(dbType));
    }

    [return: NotNullIfNotNull(nameof(value))]
    private Object? ConvertOffset(Object? value)
    {
        if (ConvertsOffsetsToUtc && value is DateTimeOffset offset)
            return offset.ToUniversalTime();

        return value;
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
            (SByte number, DbType.Int16) => (Int16) number,
            (TimeOnly time, DbType.Time) => time.ToTimeSpan(),
            (UInt16 number, DbType.Int32) => (Int32) number,
            (UInt32 number, DbType.Int64) => (Int64) number,
            (UInt64 number, DbType.Decimal) => (Decimal) number,
            (UInt64 number, DbType.Int64) => checked((Int64) number),
            _ => value
        };
    }

    private static DbType GetDefaultDbType(Type type)
    {
        if (type == typeof(Byte))
            return DbType.Byte;
        if (type == typeof(Int16) || type == typeof(SByte))
            return DbType.Int16;
        if (type == typeof(Int32) || type == typeof(UInt16))
            return DbType.Int32;
        if (type == typeof(Int64) || type == typeof(UInt32))
            return DbType.Int64;
        if (type == typeof(UInt64))
            return DbType.Decimal;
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

    private static Boolean RequiresDbType(Type type, DbType dbType)
    {
        if (type == typeof(Boolean))
            return dbType is DbType.Byte or DbType.Int16 or DbType.Int32 or DbType.Int64 or DbType.Decimal;
        if (type == typeof(DateOnly))
            return dbType is DbType.Date or DbType.DateTime or DbType.DateTime2;
        if (type == typeof(DateTime))
            return dbType is DbType.DateTime2;
        if (type == typeof(Guid))
            return dbType is DbType.Binary;
        if (type == typeof(SByte))
            return dbType is DbType.Int16;
        if (type == typeof(TimeOnly))
            return dbType is DbType.Time;
        if (type == typeof(UInt16))
            return dbType is DbType.Int32;
        if (type == typeof(UInt32))
            return dbType is DbType.Int64;
        if (type == typeof(UInt64))
            return dbType is DbType.Decimal or DbType.Int64;

        return false;
    }
}
