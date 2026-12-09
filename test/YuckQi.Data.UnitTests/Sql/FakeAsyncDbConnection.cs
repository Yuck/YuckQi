using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Data.UnitTests.Sql;

public sealed class FakeAsyncDbConnection : DbConnection
{
    private ConnectionState _state = ConnectionState.Closed;

    public List<String> Calls { get; } = [];

    public Exception? CommitFailure { get; set; }

    [AllowNull]
    public override String ConnectionString { get; set; } = String.Empty;

    public override String Database => "fake";

    public override String DataSource => "fake";

    public Exception? RollbackFailure { get; set; }

    public override String ServerVersion => "0";

    public override ConnectionState State => _state;

    public Exception? TransactionDisposeFailure { get; set; }

    public override void ChangeDatabase(String databaseName)
    {
        throw new NotSupportedException();
    }

    public override void Close()
    {
        Calls.Add("Close");

        _state = ConnectionState.Closed;
    }

    public override Task CloseAsync()
    {
        Calls.Add("CloseAsync");

        _state = ConnectionState.Closed;

        return Task.CompletedTask;
    }

    public override ValueTask DisposeAsync()
    {
        Calls.Add("DisposeAsync:Connection");

        return ValueTask.CompletedTask;
    }

    public override void Open()
    {
        Calls.Add("Open");

        _state = ConnectionState.Open;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        Calls.Add("Begin");

        return new FakeAsyncDbTransaction(this, isolationLevel);
    }

    protected override DbCommand CreateDbCommand()
    {
        throw new NotSupportedException();
    }
}
