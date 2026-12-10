using System.Data;
using Dapper;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Abstract;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Internal.Extensions;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Handlers.Write;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope>(ISqlGenerator<TDomainEntity> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null) : PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(sqlGenerator, dbTypeMap) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?;

public class PhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope, TRecord>(ISqlGenerator<TRecord> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, IMapper? mapper = null) : PhysicalDeletionHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    private const String Operation = "delete";

    private readonly RecordParameters<TRecord> _parameters = sqlGenerator is not null ? new(RecordSchema<TRecord>.Default, new DbTypeMap(dbTypeMap ?? sqlGenerator.DbTypeMap), sqlGenerator.ParameterNaming) : throw new ArgumentNullException(nameof(sqlGenerator));

    public PhysicalDeletionHandler(ISqlGenerator<TRecord> sqlGenerator, IMapper mapper) : this(sqlGenerator, null, mapper) { }

    protected override Boolean DoDelete(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var command = new CommandDefinition(sqlGenerator.GenerateDeleteCommand(), GetParameters(entity), scope);

        return connection.ExecuteWrite(command, sqlGenerator.AffectedRowsRetrieval) > 0;
    }

    protected override async Task<Boolean> DoDelete(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var command = new CommandDefinition(sqlGenerator.GenerateDeleteCommand(), GetParameters(entity), scope, cancellationToken: cancellationToken);

        return await connection.ExecuteWriteAsync(command, sqlGenerator.AffectedRowsRetrieval) > 0;
    }

    private DynamicParameters GetParameters(TDomainEntity entity)
    {
        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);

        return _parameters.ForKeyOf(record);
    }
}
