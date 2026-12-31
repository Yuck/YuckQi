using MongoDB.Driver;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb;

public class UnitOfWork : IUnitOfWork<IClientSessionHandle>
{
    private readonly IMongoClient _client;
    private IClientSessionHandle? _committing;
    private Boolean _disposed;
    private IClientSessionHandle? _failed;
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
                _failed?.Dispose();
                _failed = null;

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
        var failed = default(IClientSessionHandle?);
        var session = default(IClientSessionHandle?);

        lock (_lock)
        {
            failed = _failed;
            session = ReferenceEquals(_session, _committing) ? null : _session;

            _disposed = true;
            _failed = null;
            _session = null;
        }

        failed?.Dispose();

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

    public virtual void SaveChanges()
    {
        var session = BeginCommit(out var isRetry);
        if (session is null)
            return;

        try
        {
            if (isRetry || session.IsInTransaction)
                session.CommitTransaction();
        }
        catch (Exception)
        {
            FailCommit(session);

            throw;
        }

        EndCommit(session);
    }

    public virtual async Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var session = BeginCommit(out var isRetry);
        if (session is null)
            return;

        try
        {
            if (isRetry || session.IsInTransaction)
                await session.CommitTransactionAsync(cancellationToken);
        }
        catch (Exception)
        {
            FailCommit(session);

            throw;
        }

        EndCommit(session);
    }

    private IClientSessionHandle? BeginCommit(out Boolean isRetry)
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_committing is not null)
                throw new InvalidOperationException("An earlier SaveChanges is still committing. Wait for it to finish before saving again.");

            isRetry = _failed is not null;

            _committing = _failed ?? _session;
            _failed = null;

            return _committing;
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

    private void FailCommit(IClientSessionHandle session)
    {
        lock (_lock)
        {
            _committing = null;

            if (ReferenceEquals(_session, session))
                _session = null;

            if (! _disposed && _session is null)
            {
                _failed = session;

                return;
            }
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
