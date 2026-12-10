using System.Collections.Concurrent;
using YuckQi.Data.Exceptions;
using YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Internal;

internal sealed class StagedEntities<TIdentifier, TDomainEntity> : IStagedEntities where TIdentifier : notnull
{
    private readonly StagedComparer<TIdentifier> _comparer;
    private readonly List<KeyValuePair<TIdentifier, TDomainEntity>> _created = [];
    private Dictionary<TIdentifier, TDomainEntity> _snapshot;
    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _store;

    public ConcurrentDictionary<TIdentifier, TDomainEntity> Entities { get; }

    public Type EntityType => typeof(TDomainEntity);

    public Object Store => _store;

    public StagedEntities(ConcurrentDictionary<TIdentifier, TDomainEntity> store)
    {
        _comparer = new StagedComparer<TIdentifier>(store.Comparer);
        _store = store;
        _snapshot = ToDictionary(store.ToArray());

        Entities = new ConcurrentDictionary<TIdentifier, TDomainEntity>(_snapshot, _comparer);
    }

    public void Apply()
    {
        var current = ToDictionary(Entities.ToArray());

        foreach (var identifier in _snapshot.Keys.Where(t => ! current.ContainsKey(t)))
            _store.TryRemove(identifier, out _);

        foreach (var (identifier, entity) in current.Where(t => IsRevised(t.Key, t.Value)))
            _store[identifier] = entity;

        _created.Clear();

        Refresh();
    }

    public void Create()
    {
        foreach (var entry in Entities.ToArray().Where(t => ! _snapshot.ContainsKey(t.Key)))
        {
            if (! _store.TryAdd(entry.Key, entry.Value))
                throw new CreationException<TDomainEntity>();

            _created.Add(entry);
        }
    }

    public void Dispose()
    {
        _comparer.Dispose();
    }

    public void ThrowIfConflicting()
    {
        foreach (var (identifier, entity) in Entities.ToArray())
        {
            var isStored = _store.ContainsKey(identifier);

            if (isStored && ! _snapshot.ContainsKey(identifier))
                throw new CreationException<TDomainEntity>();
            if (! isStored && IsRevised(identifier, entity))
                throw new RevisionException<TDomainEntity, TIdentifier>(identifier);
        }
    }

    public void UndoCreate()
    {
        foreach (var entry in _created)
            _store.TryRemove(entry);

        _created.Clear();
    }

    private Boolean IsRevised(TIdentifier identifier, TDomainEntity entity)
    {
        return _snapshot.TryGetValue(identifier, out var original) && ! ReferenceEquals(original, entity);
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
