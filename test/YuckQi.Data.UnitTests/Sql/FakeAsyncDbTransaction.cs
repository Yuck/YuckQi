using System.Data;
using System.Data.Common;

namespace YuckQi.Data.UnitTests.Sql;

public sealed class FakeAsyncDbTransaction : DbTransaction
{
    private readonly FakeAsyncDbConnection _connection;

    public FakeAsyncDbTransaction(FakeAsyncDbConnection connection, IsolationLevel isolationLevel)
    {
        _connection = connection;

        IsolationLevel = isolationLevel;
    }

    public override IsolationLevel IsolationLevel { get; }

    protected override DbConnection DbConnection => _connection;

    public override void Commit()
    {
        _connection.Calls.Add("Commit");
    }

    public override async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        _connection.Calls.Add("CommitAsync");

        if (_connection.CommitFailure is not null)
            throw _connection.CommitFailure;
    }

    public override async ValueTask DisposeAsync()
    {
        await Task.Yield();

        _connection.Calls.Add("DisposeAsync:Transaction");

        if (_connection.TransactionDisposeFailure is not null)
            throw _connection.TransactionDisposeFailure;
    }

    public override void Rollback()
    {
        _connection.Calls.Add("Rollback");
    }

    public override async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        _connection.Calls.Add("RollbackAsync");

        if (_connection.RollbackFailure is not null)
            throw _connection.RollbackFailure;
    }
}
