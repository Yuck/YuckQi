using System.Collections.ObjectModel;
using System.Data;

namespace YuckQi.Data.Sql.Dapper.Filtering;

public sealed class DbTypeMap(IDictionary<Type, DbType> dictionary) : ReadOnlyDictionary<Type, DbType>(new Dictionary<Type, DbType>(dictionary))
{
    public DbTypeMap With(Type type, DbType dbType)
    {
        ArgumentNullException.ThrowIfNull(type);

        var entries = new Dictionary<Type, DbType>(this) { [type] = dbType };

        return new DbTypeMap(entries);
    }
}
