using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb;

public class UnitOfWork : IUnitOfWork<IDynamoDBContext>
{
    private readonly Boolean _ownsContext;

    public IDynamoDBContext? Scope { get; private set; }

    public UnitOfWork(IDynamoDBContext context) : this(context, false) { }

    public UnitOfWork(IDynamoDBContext context, Boolean ownsContext)
    {
        ArgumentNullException.ThrowIfNull(context);

        Scope = context;

        _ownsContext = ownsContext;
    }

    public void Dispose()
    {
        if (Scope is null)
            return;

        if (_ownsContext)
            Scope.Dispose();

        Scope = null;
    }

    public void SaveChanges()
    {
    }

    public Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
