using System.Diagnostics.CodeAnalysis;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract.Interfaces;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.Entities.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Handlers.Write.Abstract;

public abstract class CreationHandlerBase<TDomainEntity, TIdentifier, TScope>(CreationOptions<TIdentifier>? options = null, IMapper? mapper = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope, TDomainEntity>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier>;

public abstract class CreationHandlerBase<TDomainEntity, TIdentifier, TScope, TData>(CreationOptions<TIdentifier>? options = null, IMapper? mapper = null) : HandlerBase<TDomainEntity, TData>(mapper), ICreationHandler<TDomainEntity, TIdentifier, TScope?> where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier>
{
    private readonly CreationOptions<TIdentifier> _options = options ?? new CreationOptions<TIdentifier>();

    protected Boolean AllowsDefaultIdentifier => _options.AllowDefaultIdentifier;

    public TDomainEntity Create(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        entity = PreProcess(entity);
        entity.Identifier = GetCreatedIdentifier(DoCreate(entity, scope));

        return entity;
    }

    public virtual IEnumerable<TDomainEntity> Create(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        return entities.Select(entity => Create(entity, scope)).ToList();
    }

    public async Task<TDomainEntity> Create(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        entity = PreProcess(entity);
        entity.Identifier = GetCreatedIdentifier(await DoCreate(entity, scope, cancellationToken));

        return entity;
    }

    public virtual async Task<IEnumerable<TDomainEntity>> Create(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        var results = new List<TDomainEntity>();

        foreach (var entity in entities)
            results.Add(await Create(entity, scope, cancellationToken));

        return results;
    }

    protected abstract TIdentifier? DoCreate(TDomainEntity entity, TScope? scope);

    protected abstract Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken);

    protected Boolean IsIdentifierSet([NotNullWhen(true)] TIdentifier? identifier)
    {
        if (_options.AllowDefaultIdentifier)
            return identifier is not null;

        return identifier.IsSet();
    }

    protected TDomainEntity PreProcess(TDomainEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (_options.CreationMomentAssignment != PropertyHandling.Auto)
            ThrowIfUnset(entity.CreationMoment, nameof(ICreationMoment.CreationMoment), nameof(CreationOptions<TIdentifier>.CreationMomentAssignment));
        if (_options.RevisionMomentAssignment != PropertyHandling.Auto && entity is IRevisionMoment unrevised)
            ThrowIfUnset(unrevised.RevisionMoment, nameof(IRevisionMoment.RevisionMoment), nameof(CreationOptions<TIdentifier>.RevisionMomentAssignment));

        if (_options.IdentifierFactory is not null && ! entity.Identifier.IsSet())
            entity.Identifier = _options.IdentifierFactory();
        if (_options.CreationMomentAssignment == PropertyHandling.Auto)
            entity.CreationMoment = DateTime.UtcNow;
        if (_options.RevisionMomentAssignment == PropertyHandling.Auto && entity is IRevisionMoment revised)
            revised.RevisionMoment = entity.CreationMoment;

        return entity;
    }

    private TIdentifier GetCreatedIdentifier(TIdentifier? identifier)
    {
        if (IsIdentifierSet(identifier))
            return identifier;

        throw new CreationException<TDomainEntity>();
    }
}
