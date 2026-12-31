namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal sealed class FakeDerivedUnitOfWork(TestDbContext context, List<String> calls) : UnitOfWork<TestDbContext>(context)
{
    public override void SaveChanges()
    {
        base.SaveChanges();

        calls.Add("AfterSaveChanges");
    }

    public override async Task SaveChanges(CancellationToken cancellationToken)
    {
        await base.SaveChanges(cancellationToken);

        calls.Add("AfterSaveChangesAsync");
    }
}
