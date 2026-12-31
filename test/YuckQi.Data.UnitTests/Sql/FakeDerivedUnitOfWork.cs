using System.Data;
using YuckQi.Data.Sql;

namespace YuckQi.Data.UnitTests.Sql;

public sealed class FakeDerivedUnitOfWork<TScope, TDbConnection> : UnitOfWork<TScope, TDbConnection> where TScope : class, IDbTransaction where TDbConnection : class, IDbConnection
{
    private readonly List<String> _calls;

    public FakeDerivedUnitOfWork(TDbConnection connection, List<String> calls) : base(connection)
    {
        _calls = calls;
    }

    public override void SaveChanges()
    {
        base.SaveChanges();

        _calls.Add("AfterSaveChanges");
    }

    public override async Task SaveChanges(CancellationToken cancellationToken)
    {
        await base.SaveChanges(cancellationToken);

        _calls.Add("AfterSaveChangesAsync");
    }
}
