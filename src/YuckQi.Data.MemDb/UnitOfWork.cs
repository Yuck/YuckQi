using System.Collections;
using System.Collections.Concurrent;
using YuckQi.Data.Abstract.Interfaces;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

namespace YuckQi.Data.MemDb;

public class UnitOfWork<TScope> : IUnitOfWork<TScope>
{
    private readonly IReadOnlyDictionary<Type, IDictionary> _entities;
    private readonly Lock _lock = new();
    private Dictionary<Type, IStagedEntities>? _staged = [];

    public TScope Scope { get; }

    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities) : this(entities, Activator.CreateInstance<TScope>()) { }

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
        {
            if (_staged is null)
                return;

            foreach (var staged in _staged.Values)
                staged.Dispose();

            _staged = null;
        }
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

            SaveChanges([.. _staged.Values.OrderBy(t => t.EntityType.TypeHandle.Value)], 0);
        }
    }

    public Task SaveChanges(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SaveChanges();

        return Task.CompletedTask;
    }

    private static void Apply(IReadOnlyList<IStagedEntities> staged)
    {
        foreach (var entities in staged)
            entities.ThrowIfConflicting();

        try
        {
            foreach (var entities in staged)
                entities.Create();
        }
        catch (Exception)
        {
            foreach (var entities in staged)
                entities.UndoCreate();

            throw;
        }

        foreach (var entities in staged)
            entities.Apply();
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

    private static void SaveChanges(IReadOnlyList<IStagedEntities> staged, Int32 index)
    {
        if (index == staged.Count)
        {
            Apply(staged);

            return;
        }

        lock (staged[index].Store)
            SaveChanges(staged, index + 1);
    }
}

public class UnitOfWork : UnitOfWork<Object>
{
    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities) : base(entities) { }

    public UnitOfWork(IReadOnlyDictionary<Type, IDictionary> entities, Object scope) : base(entities, scope) { }
}
