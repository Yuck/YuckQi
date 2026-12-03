using System.Data.Common;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public sealed record RecordedCommand(String CommandText, IReadOnlyList<DbParameter> Parameters, CancellationToken CancellationToken, DbTransaction? Transaction)
{
    public IReadOnlyList<String> ParameterNames => Parameters.Select(t => t.ParameterName).ToArray();

    public DbParameter Parameter(String name)
    {
        return Parameters.Single(t => t.ParameterName == name);
    }

    public Object? ValueOf(String name)
    {
        return Parameter(name).Value;
    }
}
