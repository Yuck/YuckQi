using Microsoft.EntityFrameworkCore;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework;

public class UnitOfWork<TContext> : IUnitOfWork<TContext> where TContext : DbContext
{
    private readonly TContext _context;
    private readonly Boolean _ownsContext;

    public TContext Scope => _context;

    public UnitOfWork(TContext context) : this(context, false) { }

    public UnitOfWork(TContext context, Boolean ownsContext)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _ownsContext = ownsContext;
    }

    public void Dispose()
    {
        if (_ownsContext)
            _context.Dispose();
    }

    public virtual void SaveChanges()
    {
        _context.SaveChanges();
    }

    public virtual Task SaveChanges(CancellationToken cancellationToken)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
