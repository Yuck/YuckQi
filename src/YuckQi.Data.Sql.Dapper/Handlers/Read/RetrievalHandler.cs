using System.Data;
using Dapper;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Handlers.Read;

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope>(ISqlGenerator<TDomainEntity> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, Func<TIdentifier, Object?>? identifierConverter = null) : RetrievalHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(sqlGenerator, dbTypeMap, null, identifierConverter) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    public RetrievalHandler(ISqlGenerator<TDomainEntity> sqlGenerator, Func<TIdentifier, Object?> identifierConverter) : this(sqlGenerator, null, identifierConverter) { }
}

public class RetrievalHandler<TDomainEntity, TIdentifier, TScope, TRecord>(ISqlGenerator<TRecord> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, IMapper? mapper = null, Func<TIdentifier, Object?>? identifierConverter = null) : RetrievalHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    private readonly DbTypeMap _dbTypeMap = sqlGenerator is not null ? new(dbTypeMap ?? sqlGenerator.DbTypeMap) : throw new ArgumentNullException(nameof(sqlGenerator));
    private readonly RecordParameters<TRecord> _parameters = new(RecordSchema<TRecord>.Default, new DbTypeMap(dbTypeMap ?? sqlGenerator.DbTypeMap), sqlGenerator.ParameterNaming);

    public RetrievalHandler(ISqlGenerator<TRecord> sqlGenerator, IMapper mapper, Func<TIdentifier, Object?>? identifierConverter = null) : this(sqlGenerator, null, mapper, identifierConverter) { }

    protected override TDomainEntity? DoGet(TIdentifier identifier, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetByKeyQuery();
        var command = new CommandDefinition(sql, GetKeyParameters(identifier), scope);
        var record = connection.QuerySingleOrDefault<TRecord>(command);
        var entity = MapToEntity(record);

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(TIdentifier identifier, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetByKeyQuery();
        var command = new CommandDefinition(sql, GetKeyParameters(identifier), scope, cancellationToken: cancellationToken);
        var record = await connection.QuerySingleOrDefaultAsync<TRecord>(command);
        var entity = MapToEntity(record);

        return entity;
    }

    protected override TDomainEntity? DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetQuery(parameters);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope);
        var record = connection.QuerySingleOrDefault<TRecord>(command);
        var entity = MapToEntity(record);

        return entity;
    }

    protected override async Task<TDomainEntity?> DoGet(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetQuery(parameters);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope, cancellationToken: cancellationToken);
        var record = await connection.QuerySingleOrDefaultAsync<TRecord>(command);
        var entity = MapToEntity(record);

        return entity;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetQuery(parameters);
        var command = new CommandDefinition(sql, parameters?.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope);
        var records = connection.Query<TRecord>(command);
        var entities = MapToEntityCollection(records);

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoGetList(IReadOnlyCollection<FilterCriteria>? parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateGetQuery(parameters);
        var command = new CommandDefinition(sql, parameters?.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope, cancellationToken: cancellationToken);
        var records = await connection.QueryAsync<TRecord>(command);
        var entities = MapToEntityCollection(records);

        return entities;
    }

    private DynamicParameters GetKeyParameters(TIdentifier identifier)
    {
        var key = identifierConverter is null ? identifier : identifierConverter(identifier);

        return _parameters.ForKey(key);
    }
}
