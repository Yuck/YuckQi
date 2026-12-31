using System.Data;
using System.Data.Common;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.Sql;

public class UnitOfWork<TScope, TDbConnection> : IUnitOfWork<TScope>, IAsyncDisposable where TScope : class, IDbTransaction where TDbConnection : class, IDbConnection
{
    private TDbConnection? _connection;
    private readonly IsolationLevel _isolation;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private TScope? _transaction;

    public UnitOfWork(TDbConnection connection, IsolationLevel isolation = IsolationLevel.ReadCommitted)
    {
        ArgumentNullException.ThrowIfNull(connection);

        _connection = connection;
        _isolation = isolation;
    }

    public TScope Scope
    {
        get
        {
            _semaphore.Wait();

            try
            {
                if (_transaction is not null)
                    return _transaction;

                _transaction = StartTransaction();

                return _transaction;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    public void Dispose()
    {
        _semaphore.Wait();

        var (transaction, connection) = DetachResources();

        _semaphore.Release();

        if (connection is null)
            return;

        try
        {
            if (transaction is not null)
                RollBack(transaction);
        }
        finally
        {
            CloseConnection(connection);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _semaphore.WaitAsync();

        var (transaction, connection) = DetachResources();

        _semaphore.Release();

        if (connection is null)
            return;

        try
        {
            if (transaction is not null)
                await RollBackAsync(transaction);
        }
        finally
        {
            await CloseConnectionAsync(connection);
        }
    }

    public virtual void SaveChanges()
    {
        _semaphore.Wait();

        try
        {
            var transaction = DetachTransaction();
            if (transaction is null)
                return;

            try
            {
                transaction.Commit();
            }
            catch (Exception)
            {
                TryDispose(transaction);

                throw;
            }

            transaction.Dispose();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public virtual async Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            var transaction = DetachTransaction();
            if (transaction is null)
                return;

            try
            {
                await CommitAsync(transaction, cancellationToken);
            }
            catch (Exception)
            {
                await TryDisposeAsync(transaction);

                throw;
            }

            await DisposeAsync(transaction);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static void CloseConnection(TDbConnection connection)
    {
        try
        {
            connection.Close();
        }
        finally
        {
            connection.Dispose();
        }
    }

    private static async Task CloseConnectionAsync(TDbConnection connection)
    {
        if (connection is not DbConnection asynchronous)
        {
            CloseConnection(connection);

            return;
        }

        try
        {
            await asynchronous.CloseAsync();
        }
        finally
        {
            await asynchronous.DisposeAsync();
        }
    }

    private static async Task CommitAsync(TScope transaction, CancellationToken cancellationToken)
    {
        if (transaction is DbTransaction asynchronous)
            await asynchronous.CommitAsync(cancellationToken);
        else
            transaction.Commit();
    }

    private (TScope? Transaction, TDbConnection? Connection) DetachResources()
    {
        var detached = (_transaction, _connection);

        _transaction = null;
        _connection = null;

        return detached;
    }

    private TScope? DetachTransaction()
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);

        var transaction = _transaction;

        _transaction = null;

        return transaction;
    }

    private static async Task DisposeAsync(TScope transaction)
    {
        if (transaction is DbTransaction asynchronous)
            await asynchronous.DisposeAsync();
        else
            transaction.Dispose();
    }

    private static Boolean IsCleanupFailure(Exception exception)
    {
        return exception is DbException or InvalidOperationException;
    }

    private static void RollBack(TScope transaction)
    {
        try
        {
            transaction.Rollback();
        }
        catch (Exception exception) when (IsCleanupFailure(exception))
        {
        }
        finally
        {
            TryDispose(transaction);
        }
    }

    private static async Task RollBackAsync(TScope transaction)
    {
        try
        {
            if (transaction is DbTransaction asynchronous)
                await asynchronous.RollbackAsync();
            else
                transaction.Rollback();
        }
        catch (Exception exception) when (IsCleanupFailure(exception))
        {
        }
        finally
        {
            await TryDisposeAsync(transaction);
        }
    }

    private TScope StartTransaction()
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);

        if (_connection.State == ConnectionState.Closed)
            _connection.Open();

        return (TScope) _connection.BeginTransaction(_isolation);
    }

    private static void TryDispose(TScope transaction)
    {
        try
        {
            transaction.Dispose();
        }
        catch (Exception exception) when (IsCleanupFailure(exception))
        {
        }
    }

    private static async Task TryDisposeAsync(TScope transaction)
    {
        try
        {
            await DisposeAsync(transaction);
        }
        catch (Exception exception) when (IsCleanupFailure(exception))
        {
        }
    }
}
