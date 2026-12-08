using System.Collections;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.Handlers.Write;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(RevisionOptions? options) : RevisionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(options, null) where TDomainEntity : class, IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext?;

public class RevisionHandler<TDomainEntity, TIdentifier, TScope, TRecord>(RevisionOptions? options = null, IMapper? mapper = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : DbContext? where TRecord : class
{
    private const Int32 KeyBatchSize = 1000;
    private const String Operation = "revise";

    public override IEnumerable<TDomainEntity> Revise(IEnumerable<TDomainEntity> entities, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        var list = entities.ToList();

        LoadRecords(scope, MapToRecords(list));

        return base.Revise(list, scope);
    }

    public override async Task<IEnumerable<TDomainEntity>> Revise(IEnumerable<TDomainEntity> entities, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scope);

        var list = entities.ToList();

        await LoadRecords(scope, MapToRecords(list), cancellationToken);

        return await base.Revise(list, scope, cancellationToken);
    }

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);
        var entry = FindEntry(scope, record);
        if (entry is null)
            return false;

        SetValues(entry, record);

        return true;
    }

    protected override async Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);
        var entry = await FindEntry(scope, record, cancellationToken);
        if (entry is null)
            return false;

        SetValues(entry, record);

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
            throw new InvalidOperationException($"'{typeof(TRecord).Name}' has no primary key, so it cannot be revised.");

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

    private static IEnumerable<IQueryable<TRecord>> GetStoredRecordsQueries(DbContext context, IEnumerable<TRecord> records)
    {
        var key = context.Model.FindEntityType(typeof(TRecord))?.FindPrimaryKey();
        if (key is not { Properties.Count: 1 })
            return [];

        var property = key.Properties[0];
        var values = records.Select(t => context.Entry(t).Property(property).CurrentValue).OfType<Object>().ToList();

        return values.Chunk(KeyBatchSize).Select(t => GetStoredRecordsQuery(context, property, t));
    }

    private static IQueryable<TRecord> GetStoredRecordsQuery(DbContext context, IProperty property, IEnumerable<Object> keys)
    {
        var listType = typeof(List<>).MakeGenericType(property.ClrType);
        var values = (IList) (Activator.CreateInstance(listType) ?? throw new InvalidOperationException());

        foreach (var key in keys)
            values.Add(key);

        var box = Activator.CreateInstance(typeof(StrongBox<>).MakeGenericType(listType), values) ?? throw new InvalidOperationException();
        var captured = Expression.Field(Expression.Constant(box), nameof(StrongBox<Object>.Value));
        var parameter = Expression.Parameter(typeof(TRecord));
        var column = Expression.Call(typeof(EF), nameof(EF.Property), [property.ClrType], parameter, Expression.Constant(property.Name));
        var contains = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [property.ClrType], captured, column);
        var predicate = Expression.Lambda<Func<TRecord, Boolean>>(contains, parameter);

        return context.Set<TRecord>().AsTracking().Where(predicate);
    }

    private static Boolean IsOwnedReference(ReferenceEntry reference)
    {
        return reference.Metadata is INavigation { ForeignKey.IsOwnership: true, IsOnDependent: false };
    }

    private static void LoadRecords(DbContext context, IEnumerable<TRecord> records)
    {
        foreach (var query in GetStoredRecordsQueries(context, records))
            query.Load();
    }

    private static async Task LoadRecords(DbContext context, IEnumerable<TRecord> records, CancellationToken cancellationToken)
    {
        foreach (var query in GetStoredRecordsQueries(context, records))
            await query.LoadAsync(cancellationToken);
    }

    private IEnumerable<TRecord> MapToRecords(IEnumerable<TDomainEntity> entities)
    {
        foreach (var entity in entities)
            if (MapToData(entity) is { } record)
                yield return record;
    }

    private static void SetValues(EntityEntry entry, Object values)
    {
        if (ReferenceEquals(entry.Entity, values))
            return;

        var temporaryKeys = entry.Properties.Where(t => t.Metadata.IsPrimaryKey() && t.IsTemporary).ToList();

        entry.CurrentValues.SetValues(values);

        foreach (var key in temporaryKeys)
            key.IsTemporary = true;

        foreach (var reference in entry.References.Where(IsOwnedReference))
            SetValues(reference, reference.Metadata.GetGetter().GetClrValue(values));
    }

    private static void SetValues(ReferenceEntry reference, Object? values)
    {
        var target = reference.TargetEntry;
        if (target is not null && values is not null)
            SetValues(target, values);
        else
            reference.CurrentValue = values;
    }
}
