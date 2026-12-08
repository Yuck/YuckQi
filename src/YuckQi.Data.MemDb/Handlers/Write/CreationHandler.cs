using System.Collections.Concurrent;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.MemDb.Internal;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.Handlers.Write;

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(ConcurrentDictionary<TIdentifier, TDomainEntity> entities, CreationOptions<TIdentifier>? options = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?>(options) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier>
{
    private readonly ObjectCopier _copier = new();

    private readonly ConcurrentDictionary<TIdentifier, TDomainEntity> _entities = entities ?? throw new ArgumentNullException(nameof(entities));

    protected override TIdentifier? DoCreate(TDomainEntity entity, TScope? scope)
    {
        if (! IsIdentifierSet(entity.Identifier))
            throw new InvalidOperationException("Entity identifier must be set.");

        return _entities.TryAdd(entity.Identifier, _copier.Copy(entity)) ? entity.Identifier : throw new CreationException<TDomainEntity>();
    }

    protected override Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(DoCreate(entity, scope));
    }
}
