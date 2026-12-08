using System.Collections.Concurrent;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Handlers.Write;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope>(ConcurrentDictionary<TIdentifier, TDomainEntity> entities) : PhysicalDeletionHandlerBase<TDomainEntity, TIdentifier, TScope?> where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier>
{
    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _entities = entities ?? throw new ArgumentNullException(nameof(entities));

    protected override Boolean DoDelete(TDomainEntity entity, TScope? scope)
    {
        if (entity.Identifier is null)
            throw new InvalidOperationException("Entity identifier must not be null.");

        return _entities.TryRemove(entity.Identifier, out _);
    }

    protected override Task<Boolean> DoDelete(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoDelete(entity, scope));
    }
}
