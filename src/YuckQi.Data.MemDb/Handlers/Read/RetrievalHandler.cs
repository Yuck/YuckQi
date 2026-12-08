using System.Collections.Concurrent;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.MemDb.Filtering.Internal.Extensions;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope>(ConcurrentDictionary<TIdentifier, TDomainEntity> entities, StringComparison containsComparison) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?> where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier>
{
    private readonly StringComparison _containsComparison = Enum.IsDefined(containsComparison) ? containsComparison : throw new ArgumentOutOfRangeException(nameof(containsComparison));

    private readonly ObjectCopier _copier = new();

    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _entities = entities ?? throw new ArgumentNullException(nameof(entities));

    public RetrievalHandler(ConcurrentDictionary<TIdentifier, TDomainEntity> entities) : this(entities, StringComparison.OrdinalIgnoreCase) { }

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        if (! _entities.TryGetValue(identifier, out var entity))
            return default;

        return _copier.Copy(entity);
    }

    protected override Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoGet(identifier, scope));
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        var predicate = parameters.ToPredicate<TDomainEntity>(_containsComparison);
        var entity = _entities.Values.SingleOrDefault(predicate);

        return _copier.Copy(entity);
    }

    protected override Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoGet(parameters, scope));
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        var values = _entities.Values;
        if (parameters is null)
            return [.. values.Select(t => _copier.Copy(t))];

        var predicate = parameters.ToPredicate<TDomainEntity>(_containsComparison);

        return [.. values.Where(predicate).Select(t => _copier.Copy(t))];
    }

    protected override Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoGetList(parameters, scope));
    }
}
