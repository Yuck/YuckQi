using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Write;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope> : PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity> where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null) : PhysicalDeletionHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IAsyncDocumentSession?
{
    protected override Boolean DoDelete(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return Task.Run(() => DoDelete(entity, scope, CancellationToken.None)).GetAwaiter().GetResult();
    }

    protected override async Task<Boolean> DoDelete(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        typeof(TDocument).ThrowIfSessionMismatch(scope);

        var id = entity.Identifier.ToDocumentId(typeof(TDocument), scope.Advanced.DocumentStore.Conventions);
        if (! await scope.Advanced.ExistsAsync(id, cancellationToken))
            return false;

        var tracked = scope.Advanced.IsLoaded(id) ? await scope.LoadAsync<Object>(id, cancellationToken) : null;
        if (tracked is not null)
            scope.Delete(tracked);
        else
            scope.Delete(id);

        return true;
    }
}
