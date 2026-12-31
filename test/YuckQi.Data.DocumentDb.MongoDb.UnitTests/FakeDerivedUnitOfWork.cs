using MongoDB.Driver;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests;

public sealed class FakeDerivedUnitOfWork(IMongoClient client, List<String> calls) : UnitOfWork(client)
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
