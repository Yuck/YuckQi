using System.Data;
using YuckQi.Data.Sql.Dapper.Filtering;

namespace YuckQi.Data.Sql.Dapper.PostgreSql;

public static class DbTypes
{
    public static DbTypeMap Default { get; } = new(new Dictionary<Type, DbType>
    {
        { typeof(Boolean), DbType.Boolean },
        { typeof(Byte), DbType.Byte },
        { typeof(Byte[]), DbType.Binary },
        { typeof(DateOnly), DbType.Date },
        { typeof(DateTime), DbType.DateTime2 },
        { typeof(DateTimeOffset), DbType.DateTimeOffset },
        { typeof(Decimal), DbType.Decimal },
        { typeof(Double), DbType.Double },
        { typeof(Guid), DbType.Guid },
        { typeof(Int16), DbType.Int16 },
        { typeof(Int32), DbType.Int32 },
        { typeof(Int64), DbType.Int64 },
        { typeof(Single), DbType.Single },
        { typeof(String), DbType.AnsiString },
        { typeof(TimeOnly), DbType.Time }
    });
}
