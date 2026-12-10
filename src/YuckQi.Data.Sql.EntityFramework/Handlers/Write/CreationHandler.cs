using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.Entities.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Handlers.Write;

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(CreationOptions<TIdentifier>? options = null) : CreationHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null) where TDomainEntity : class, IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext?;

public class CreationHandler<TDomainEntity, TIdentifier, TScope, TRecord>(CreationOptions<TIdentifier>? options, IMapper? mapper = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext? where TRecord : class
{
    private const String Operation = "create";

    protected override TIdentifier? DoCreate(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);

        scope.Set<TRecord>().Add(record);

        return GetAddedIdentifier(scope, entity, record);
    }

    protected override async Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);

        await scope.Set<TRecord>().AddAsync(record, cancellationToken);

        return GetAddedIdentifier(scope, entity, record);
    }

    private static void CopyIdentifierOnSave(DbContext context, PropertyEntry key, TDomainEntity entity)
    {
        void OnSaveChangesFailed(Object? sender, SaveChangesFailedEventArgs args)
        {
            if (key.EntityEntry.State == EntityState.Detached)
                Unsubscribe();
        }

        void OnSavedChanges(Object? sender, SavedChangesEventArgs args)
        {
            var detached = key.EntityEntry.State == EntityState.Detached;
            if (! detached && key.IsTemporary)
                return;

            Unsubscribe();

            if (! detached && ToIdentifier(key.CurrentValue) is { } identifier)
                entity.Identifier = identifier;
        }

        void Unsubscribe()
        {
            context.SavedChanges -= OnSavedChanges;
            context.SaveChangesFailed -= OnSaveChangesFailed;
        }

        context.SavedChanges += OnSavedChanges;
        context.SaveChangesFailed += OnSaveChangesFailed;
    }

    private TIdentifier? GetAddedIdentifier(DbContext context, TDomainEntity entity, TRecord record)
    {
        var entry = context.Entry(record);
        var identifier = default(TIdentifier);

        try
        {
            identifier = GetIdentifier(context, entry, entity);
        }
        finally
        {
            if (! IsIdentifierSet(identifier))
                entry.State = EntityState.Detached;
        }

        return identifier;
    }

    private static InvalidOperationException GetConversionException(Object value, Exception? inner)
    {
        var message = $"Unable to convert the '{typeof(TRecord).Name}' key value '{value}' of type '{value.GetType().Name}' to identifier type '{typeof(TIdentifier).Name}'. Give the identifier type a public constructor that takes the key value, or set the identifier before creating the entity.";

        return new InvalidOperationException(message, inner);
    }

    private static TIdentifier GetConvertedIdentifier(Object value)
    {
        var constructor = typeof(TIdentifier).GetConstructor([value.GetType()]);
        if (constructor?.Invoke([value]) is TIdentifier constructed)
            return constructed;

        try
        {
            if (Convert.ChangeType(value, typeof(TIdentifier), CultureInfo.InvariantCulture) is TIdentifier converted)
                return converted;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            throw GetConversionException(value, exception);
        }

        throw GetConversionException(value, null);
    }

    private static TIdentifier? GetIdentifier(DbContext context, EntityEntry<TRecord> entry, TDomainEntity entity)
    {
        var hasTemporaryKey = entry.Properties.Any(t => t.Metadata.IsPrimaryKey() && t.IsTemporary);
        if (! hasTemporaryKey && entity.Identifier.IsSet())
            return entity.Identifier;

        var key = GetKeyProperty(entry);
        if (! key.IsTemporary)
            return ToIdentifier(key.CurrentValue);

        ThrowIfStoreKeyNotConvertible(key.Metadata.ClrType);

        var identifier = ToIdentifier(key.CurrentValue);

        CopyIdentifierOnSave(context, key, entity);

        return identifier;
    }

    private static PropertyEntry GetKeyProperty(EntityEntry<TRecord> entry)
    {
        var properties = entry.Metadata.FindPrimaryKey()?.Properties;
        if (properties is { Count: 1 })
            return entry.Property(properties[0]);

        throw new NotSupportedException($"'{typeof(TRecord).Name}' does not have a single-column primary key, so its identifier cannot be read back after it is added. Set the identifier before creating the entity.");
    }

    private static void ThrowIfStoreKeyNotConvertible(Type keyType)
    {
        var type = Nullable.GetUnderlyingType(keyType) ?? keyType;
        if (type == typeof(TIdentifier) || typeof(TIdentifier).GetConstructor([type]) is not null)
            return;

        throw new NotSupportedException($"'{typeof(TRecord).Name}' has a database-generated key of type '{type.Name}', which cannot be copied to identifier type '{typeof(TIdentifier).Name}' after save without risking a failed conversion. Use '{type.Name}' as the identifier type, give the identifier type a public constructor that takes '{type.Name}', or set the identifier before creating the entity.");
    }

    private static TIdentifier? ToIdentifier(Object? value)
    {
        if (value is null)
            return default;
        if (value is TIdentifier identifier)
            return identifier;

        return GetConvertedIdentifier(value);
    }
}
