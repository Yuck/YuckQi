using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Handlers.Write;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope> : PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity> where TDomainEntity : class, IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext?;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope, TRecord>(IMapper? mapper = null) : PhysicalDeletionHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext? where TRecord : class
{
    private const String Operation = "delete";

    protected override Boolean DoDelete(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);
        var entry = FindEntry(scope, record);
        if (entry is null)
            return false;

        scope.Set<TRecord>().Remove(entry.Entity);

        return true;
    }

    protected override async Task<Boolean> DoDelete(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);
        var entry = await FindEntry(scope, record, cancellationToken);
        if (entry is null)
            return false;

        scope.Set<TRecord>().Remove(entry.Entity);

        return true;
    }

    private static EntityEntry<TRecord>? FindEntry(DbContext context, TRecord record)
    {
        var source = context.Entry(record);
        var stored = context.Set<TRecord>().Find(GetKeyValues(source));

        return stored is not null ? GetLiveEntry(context.Entry(stored), source) : null;
    }

    private static async Task<EntityEntry<TRecord>?> FindEntry(DbContext context, TRecord record, CancellationToken cancellationToken)
    {
        var source = context.Entry(record);
        var stored = await context.Set<TRecord>().FindAsync(GetKeyValues(source), cancellationToken);

        return stored is not null ? GetLiveEntry(context.Entry(stored), source) : null;
    }

    private static Object?[] GetKeyValues(EntityEntry<TRecord> entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key is null)
            throw new InvalidOperationException($"'{typeof(TRecord).Name}' has no primary key, so it cannot be deleted.");

        return key.Properties.Select(t => entry.Property(t).CurrentValue).ToArray();
    }

    private static EntityEntry<TRecord>? GetLiveEntry(EntityEntry<TRecord> entry, EntityEntry<TRecord> source)
    {
        if (entry.State == EntityState.Deleted)
            return null;

        foreach (var token in entry.Properties.Where(t => t.Metadata.IsConcurrencyToken && ! t.Metadata.IsShadowProperty()))
        {
            var value = source.Property(token.Metadata).CurrentValue;

            token.OriginalValue = value;
            token.CurrentValue = value;
            token.IsModified = false;
        }

        return entry;
    }
}
