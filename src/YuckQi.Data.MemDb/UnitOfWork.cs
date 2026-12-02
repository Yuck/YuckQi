using System.Collections;
using System.Collections.Concurrent;
using YuckQi.Data.Abstract.Interfaces;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

namespace YuckQi.Data.MemDb;

public class UnitOfWork<TScope> : IUnitOfWork<TScope> where TScope : new()
{
    private readonly IReadOnlyDictionary<Type, IDictionary> _entities;
    private readonly Object _lock = new();
    private Dictionary<Type, IStagedEntities>? _staged = [];

    public TScope Scope { get; }

    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities) : this(entities, new TScope()) { }

    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities, TScope scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        _entities = entities;

        Scope = scope;
    }

    public void Dispose()
    {
        lock (_lock)
            _staged = null;
    }

    public ConcurrentDictionary<TIdentifier, TDomainEntity> GetEntities<TDomainEntity, TIdentifier>() where TIdentifier : notnull
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_staged is null, this);

            var key = typeof(TDomainEntity);
            if (! _staged.TryGetValue(key, out var existing))
            {
                var staged = new StagedEntities<TIdentifier, TDomainEntity>(GetStore<TDomainEntity, TIdentifier>());

                _staged.Add(key, staged);

                return staged.Entities;
            }

            if (existing is not StagedEntities<TIdentifier, TDomainEntity> current)
                throw new InvalidCastException(GetMismatchMessage<TDomainEntity, TIdentifier>(GetStore(key)));

            return current.Entities;
        }
    }

    public void SaveChanges()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_staged is null, this);

            lock (_entities)
            {
                foreach (var staged in _staged.Values)
                    staged.ThrowIfConflicting();

                foreach (var staged in _staged.Values)
                    staged.Apply();
            }
        }
    }

    public Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SaveChanges();

        return Task.CompletedTask;
    }

    private static String GetMismatchMessage<TDomainEntity, TIdentifier>(IDictionary store)
    {
        return $"The entities for '{typeof(TDomainEntity).FullName}' must be a ConcurrentDictionary<{typeof(TIdentifier).Name}, {typeof(TDomainEntity).Name}>, but are a '{store.GetType()}'.";
    }

    private IDictionary GetStore(Type key)
    {
        if (! _entities.TryGetValue(key, out var store))
            throw new KeyNotFoundException($"'{key.FullName}' does not exist in the collection.");

        return store;
    }

    private ConcurrentDictionary<TIdentifier, TDomainEntity> GetStore<TDomainEntity, TIdentifier>() where TIdentifier : notnull
    {
        var store = GetStore(typeof(TDomainEntity));
        if (store is not ConcurrentDictionary<TIdentifier, TDomainEntity> entities)
            throw new InvalidCastException(GetMismatchMessage<TDomainEntity, TIdentifier>(store));

        return entities;
    }
}

public class UnitOfWork : UnitOfWork<Object>
{
    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities) : base(entities) { }

    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities, Object scope) : base(entities, scope) { }
}
