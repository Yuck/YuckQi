using System.Data;
using System.Data.Common;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public sealed class RecordingDbTransaction(RecordingDbConnection connection) : DbTransaction
{
    public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;

    protected override DbConnection DbConnection => connection;

    public override void Commit() { }

    public override void Rollback() { }
}
