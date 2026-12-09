using System.Data;
using Dapper;
using YuckQi.Data.Sql.Dapper.Schema;

namespace YuckQi.Data.Sql.Dapper.Internal.Extensions;

internal static class DbConnectionExtensions
{
    public static Int32 ExecuteWrite(this IDbConnection connection, CommandDefinition command, AffectedRowsRetrieval retrieval)
    {
        if (retrieval == AffectedRowsRetrieval.Scalar)
            return connection.ExecuteScalar<Int32>(command);

        return connection.Execute(command);
    }

    public static Task<Int32> ExecuteWriteAsync(this IDbConnection connection, CommandDefinition command, AffectedRowsRetrieval retrieval)
    {
        if (retrieval == AffectedRowsRetrieval.Scalar)
            return connection.ExecuteScalarAsync<Int32>(command);

        return connection.ExecuteAsync(command);
    }
}
