using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb;

public class UnitOfWork : IUnitOfWork<IDynamoDBContext>
{
    private IDynamoDBContext? _context;
    private readonly Boolean _ownsContext;

    public IDynamoDBContext Scope => _context ?? throw new ObjectDisposedException(GetType().FullName);

    public UnitOfWork(IDynamoDBContext context) : this(context, false) { }

    public UnitOfWork(IDynamoDBContext context, Boolean ownsContext)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _ownsContext = ownsContext;
    }

    public void Dispose()
    {
        if (_context is null)
            return;

        if (_ownsContext)
            _context.Dispose();

        _context = null;
    }

    public void SaveChanges()
    {
        ObjectDisposedException.ThrowIf(_context is null, this);
    }

    public Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SaveChanges();

        return Task.CompletedTask;
    }
}
