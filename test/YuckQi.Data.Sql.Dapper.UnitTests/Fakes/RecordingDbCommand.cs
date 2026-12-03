using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public sealed class RecordingDbCommand(RecordingDbConnection connection) : DbCommand
{
    private readonly RecordingDbParameterCollection _parameters = new();

    [AllowNull]
    public override String CommandText { get; set; } = String.Empty;

    public override Int32 CommandTimeout { get; set; }

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override Boolean DesignTimeVisible { get; set; }

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbConnection? DbConnection { get; set; } = connection;

    protected override DbParameterCollection DbParameterCollection => _parameters;

    protected override DbTransaction? DbTransaction { get; set; }

    public override void Cancel() { }

    public override Int32 ExecuteNonQuery()
    {
        Record(CancellationToken.None);

        return connection.RowsAffected;
    }

    public override Task<Int32> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        Record(cancellationToken);

        return Task.FromResult(connection.RowsAffected);
    }

    public override Object? ExecuteScalar()
    {
        Record(CancellationToken.None);

        return connection.ScalarResult;
    }

    public override Task<Object?> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        Record(cancellationToken);

        return Task.FromResult(connection.ScalarResult);
    }

    public override void Prepare() { }

    protected override DbParameter CreateDbParameter()
    {
        return new RecordingDbParameter();
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        Record(CancellationToken.None);

        return connection.CreateReader();
    }

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        Record(cancellationToken);

        return Task.FromResult(connection.CreateReader());
    }

    private void Record(CancellationToken cancellationToken)
    {
        foreach (var parameter in _parameters.ToArray().Where(t => t.Direction != ParameterDirection.Input))
        {
            if (connection.OutputValues.TryGetValue(parameter.ParameterName, out var value))
                parameter.Value = value;
        }

        connection.Commands.Add(new RecordedCommand(CommandText, _parameters.ToArray(), cancellationToken, DbTransaction));
    }
}
