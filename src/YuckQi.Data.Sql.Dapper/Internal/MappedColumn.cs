using System.Reflection;

namespace YuckQi.Data.Sql.Dapper.Internal;

internal sealed record MappedColumn(PropertyInfo Property, String Column);
