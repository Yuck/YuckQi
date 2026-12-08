using System.Collections.Concurrent;
using YuckQi.Data.Exceptions;
using YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Internal;

internal sealed class StagedEntities<TIdentifier, TDomainEntity> : IStagedEntities where TIdentifier : notnull
{
    private Dictionary<TIdentifier, TDomainEntity> _snapshot;
    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _store;

    public ConcurrentDictionary<TIdentifier, TDomainEntity> Entities { get; }

    public StagedEntities(ConcurrentDictionary<TIdentifier, TDomainEntity> store)
    {
        _store = store;
        _snapshot = ToDictionary(store.ToArray());

        Entities = new ConcurrentDictionary<TIdentifier, TDomainEntity>(_snapshot, store.Comparer);
    }

    public void Apply()
    {
        var current = ToDictionary(Entities.ToArray());

        foreach (var identifier in _snapshot.Keys.Where(t => ! current.ContainsKey(t)))
            _store.TryRemove(identifier, out _);

        foreach (var (identifier, entity) in current.Where(t => IsChanged(t.Key, t.Value)))
            _store[identifier] = entity;

        Refresh();
    }

    public void ThrowIfConflicting()
    {
        foreach (var identifier in Entities.Keys)
            if (! _snapshot.ContainsKey(identifier) && _store.ContainsKey(identifier))
                throw new CreationException<TDomainEntity>();
    }

    private Boolean IsChanged(TIdentifier identifier, TDomainEntity entity)
    {
        if (! _snapshot.TryGetValue(identifier, out var original))
            return true;

        return ! ReferenceEquals(original, entity);
    }

    private void Refresh()
    {
        var latest = ToDictionary(_store.ToArray());

        foreach (var identifier in Entities.Keys.Where(t => ! latest.ContainsKey(t)))
            Entities.TryRemove(identifier, out _);

        foreach (var (identifier, entity) in latest)
            Entities[identifier] = entity;

        _snapshot = latest;
    }

    private Dictionary<TIdentifier, TDomainEntity> ToDictionary(IEnumerable<KeyValuePair<TIdentifier, TDomainEntity>> entities)
    {
        return new Dictionary<TIdentifier, TDomainEntity>(entities, _store.Comparer);
    }
}
