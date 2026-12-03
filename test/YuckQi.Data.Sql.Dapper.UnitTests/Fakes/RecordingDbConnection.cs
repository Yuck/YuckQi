using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Fakes;

public class RecordingDbConnection : DbConnection
{
    private readonly Queue<DataTable> _results = new();

    public List<RecordedCommand> Commands { get; } = [];

    [AllowNull]
    public override String ConnectionString { get; set; } = String.Empty;

    public override String Database => "recording";

    public Dictionary<String, Object?> OutputValues { get; } = [];

    public override String DataSource => "recording";

    public Int32 RowsAffected { get; set; } = 1;

    public Object? ScalarResult { get; set; } = 0;

    public override String ServerVersion => "1.0";

    public override ConnectionState State => ConnectionState.Open;

    public RecordingDbTransaction BeginRecordingTransaction()
    {
        return new RecordingDbTransaction(this);
    }

    public override void ChangeDatabase(String databaseName) { }

    public override void Close() { }

    public void EnqueueResult(DataTable table)
    {
        _results.Enqueue(table);
    }

    public override void Open() { }

    internal DbDataReader CreateReader()
    {
        var table = _results.TryDequeue(out var result) ? result : new DataTable();

        return table.CreateDataReader();
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        return new RecordingDbTransaction(this);
    }

    protected override DbCommand CreateDbCommand()
    {
        return new RecordingDbCommand(this);
    }
}
