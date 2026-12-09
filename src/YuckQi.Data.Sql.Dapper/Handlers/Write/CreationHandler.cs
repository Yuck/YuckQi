using System.Data;
using Dapper;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Internal.Extensions;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Handlers.Write;

public class CreationHandler<TDomainEntity, TIdentifier, TScope>(ISqlGenerator<TDomainEntity> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, CreationOptions<TIdentifier>? options = null) : CreationHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(sqlGenerator, dbTypeMap, options) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    public CreationHandler(ISqlGenerator<TDomainEntity> sqlGenerator, CreationOptions<TIdentifier> options) : this(sqlGenerator, null, options) { }
}

public class CreationHandler<TDomainEntity, TIdentifier, TScope, TRecord>(ISqlGenerator<TRecord> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, CreationOptions<TIdentifier>? options = null, IMapper? mapper = null) : CreationHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, ICreationMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    private const String Operation = "create";

    private readonly RecordParameters<TRecord> _parameters = sqlGenerator is not null ? new(RecordSchema<TRecord>.Default, new DbTypeMap(dbTypeMap ?? sqlGenerator.DbTypeMap), sqlGenerator.ParameterNaming) : throw new ArgumentNullException(nameof(sqlGenerator));

    public CreationHandler(ISqlGenerator<TRecord> sqlGenerator, CreationOptions<TIdentifier>? options, IMapper mapper) : this(sqlGenerator, null, options, mapper) { }

    private Boolean ReturnsKeyInOutputParameter => _parameters.Schema.GeneratedKeyProperty is not null && sqlGenerator.GeneratedKeyRetrieval == GeneratedKeyRetrieval.OutputParameter;

    protected override TIdentifier? DoCreate(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var record = MapToRecord(entity);
        var assignedKey = _parameters.Schema.AssignKey(record, AllowsDefaultIdentifier);
        var parameters = GetParameters(record);
        var command = new CommandDefinition(sqlGenerator.GenerateInsertCommand(), parameters, scope);

        if (_parameters.Schema.GeneratedKeyProperty is null)
            return connection.ExecuteWrite(command, sqlGenerator.AffectedRowsRetrieval) > 0 ? GetIdentifier(entity, assignedKey) : default;

        if (! ReturnsKeyInOutputParameter)
            return _parameters.Schema.ToIdentifier<TIdentifier>(connection.ExecuteScalar(command));

        connection.Execute(command);

        return _parameters.Schema.ToIdentifier<TIdentifier>(_parameters.GetGeneratedKeyOutput(parameters));
    }

    protected override async Task<TIdentifier?> DoCreate(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var record = MapToRecord(entity);
        var assignedKey = _parameters.Schema.AssignKey(record, AllowsDefaultIdentifier);
        var parameters = GetParameters(record);
        var command = new CommandDefinition(sqlGenerator.GenerateInsertCommand(), parameters, scope, cancellationToken: cancellationToken);

        if (_parameters.Schema.GeneratedKeyProperty is null)
            return await connection.ExecuteWriteAsync(command, sqlGenerator.AffectedRowsRetrieval) > 0 ? GetIdentifier(entity, assignedKey) : default;

        if (! ReturnsKeyInOutputParameter)
            return _parameters.Schema.ToIdentifier<TIdentifier>(await connection.ExecuteScalarAsync(command));

        await connection.ExecuteAsync(command);

        return _parameters.Schema.ToIdentifier<TIdentifier>(_parameters.GetGeneratedKeyOutput(parameters));
    }

    private TIdentifier? GetIdentifier(TDomainEntity entity, Object? assignedKey)
    {
        return assignedKey is null ? entity.Identifier : _parameters.Schema.ToIdentifier<TIdentifier>(assignedKey);
    }

    private DynamicParameters GetParameters(TRecord record)
    {
        var parameters = _parameters.ForInsert(record);

        if (ReturnsKeyInOutputParameter)
            _parameters.AddGeneratedKeyOutput(parameters);

        return parameters;
    }

    private TRecord MapToRecord(TDomainEntity entity)
    {
        return MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);
    }
}
