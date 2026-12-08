using MongoDB.Driver;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb;

public class UnitOfWork : IUnitOfWork<IClientSessionHandle>
{
    private readonly IMongoClient _client;
    private IClientSessionHandle? _committing;
    private Boolean _disposed;
    private readonly Lock _lock = new ();
    private readonly ClientSessionOptions? _options;
    private IClientSessionHandle? _session;
    private readonly Boolean _transactional;

    public IClientSessionHandle Scope
    {
        get
        {
            lock (_lock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                if (_session is not null)
                    return _session;

                _session = StartSession();

                return _session;
            }
        }
    }

    public UnitOfWork(IMongoClient client, ClientSessionOptions? options = null, Boolean transactional = true)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
        _options = options;
        _transactional = transactional;
    }

    public void Dispose()
    {
        var session = default(IClientSessionHandle?);

        lock (_lock)
        {
            session = ReferenceEquals(_session, _committing) ? null : _session;

            _disposed = true;
            _session = null;
        }

        if (session is null)
            return;

        try
        {
            if (session.IsInTransaction)
                session.AbortTransaction();
        }
        finally
        {
            session.Dispose();
        }
    }

    public void SaveChanges()
    {
        var session = BeginCommit();
        if (session is null)
            return;

        try
        {
            if (session.IsInTransaction)
                session.CommitTransaction();
        }
        finally
        {
            EndCommit(session);
        }
    }

    public async Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var session = BeginCommit();
        if (session is null)
            return;

        try
        {
            if (session.IsInTransaction)
                await session.CommitTransactionAsync(cancellationToken);
        }
        finally
        {
            EndCommit(session);
        }
    }

    private IClientSessionHandle? BeginCommit()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_committing is not null)
                throw new InvalidOperationException("An earlier SaveChanges is still committing. Wait for it to finish before saving again.");

            _committing = _session;

            return _session;
        }
    }

    private void EndCommit(IClientSessionHandle session)
    {
        lock (_lock)
        {
            _committing = null;

            if (ReferenceEquals(_session, session))
                _session = null;
        }

        session.Dispose();
    }

    private TransactionOptions GetTransactionOptions()
    {
        var defaults = _options?.DefaultTransactionOptions;
        if (defaults is null)
            return new TransactionOptions(readPreference: ReadPreference.Primary);

        if (defaults.ReadPreference is not null)
            return defaults;

        return defaults.With(readPreference: ReadPreference.Primary);
    }

    private IClientSessionHandle StartSession()
    {
        var session = _client.StartSession(_options);
        if (! _transactional)
            return session;

        try
        {
            session.StartTransaction(GetTransactionOptions());
        }
        catch (Exception)
        {
            session.Dispose();

            throw;
        }

        return session;
    }
}
