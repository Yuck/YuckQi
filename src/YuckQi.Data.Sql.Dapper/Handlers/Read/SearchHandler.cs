using System.Data;
using Dapper;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope>(ISqlGenerator<TDomainEntity> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null) : SearchHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(sqlGenerator, dbTypeMap) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?;

public class SearchHandler<TDomainEntity, TIdentifier, TScope, TRecord>(ISqlGenerator<TRecord> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, IMapper? mapper = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    private readonly DbTypeMap _dbTypeMap = sqlGenerator is not null ? new(dbTypeMap ?? sqlGenerator.DbTypeMap) : throw new ArgumentNullException(nameof(sqlGenerator));

    public SearchHandler(ISqlGenerator<TRecord> sqlGenerator, IMapper mapper) : this(sqlGenerator, null, mapper) { }

    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateCountQuery(parameters);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope);
        var total = connection.ExecuteScalar<Int32>(command);

        return total;
    }

    protected override Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateCountQuery(parameters);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope, cancellationToken: cancellationToken);
        var total = connection.ExecuteScalarAsync<Int32>(command);

        return total;
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateSearchQuery(parameters, page, sort);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope);
        var records = connection.Query<TRecord>(command);
        var entities = MapToEntityCollection(records);

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var sql = sqlGenerator.GenerateSearchQuery(parameters, page, sort);
        var command = new CommandDefinition(sql, parameters.ToDynamicParameters(_dbTypeMap, sqlGenerator.ParameterLimit), scope, cancellationToken: cancellationToken);
        var records = await connection.QueryAsync<TRecord>(command);
        var entities = MapToEntityCollection(records);

        return entities;
    }
}
