using System.Collections.Concurrent;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Handlers.Write;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(ConcurrentDictionary<TIdentifier, TDomainEntity> entities, RevisionOptions? options = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?>(options) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier>
{
    private readonly ObjectCopier _copier = new();

    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _entities = entities ?? throw new ArgumentNullException(nameof(entities));

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        if (entity.Identifier is null)
            throw new InvalidOperationException("Entity identifier must not be null.");

        if (! _entities.TryGetValue(entity.Identifier, out var current))
            throw new RevisionException<TDomainEntity, TIdentifier>(entity.Identifier);

        return _entities.TryUpdate(entity.Identifier, _copier.Copy(entity), current);
    }

    protected override Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoRevise(entity, scope));
    }
}
