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

public class RevisionHandler<TDomainEntity, TIdentifier, TScope>(ISqlGenerator<TDomainEntity> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, RevisionOptions? options = null) : RevisionHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(sqlGenerator, dbTypeMap, options) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    public RevisionHandler(ISqlGenerator<TDomainEntity> sqlGenerator, RevisionOptions options) : this(sqlGenerator, null, options) { }
}

public class RevisionHandler<TDomainEntity, TIdentifier, TScope, TRecord>(ISqlGenerator<TRecord> sqlGenerator, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null, RevisionOptions? options = null, IMapper? mapper = null) : RevisionHandlerBase<TDomainEntity, TIdentifier, TScope?, TRecord>(options, mapper) where TDomainEntity : IDomainEntity<TIdentifier>, IRevisionMoment where TIdentifier : IEquatable<TIdentifier> where TScope : IDbTransaction?
{
    private const String Operation = "revise";

    private readonly RecordParameters<TRecord> _parameters = sqlGenerator is not null ? new(RecordSchema<TRecord>.Default, new DbTypeMap(dbTypeMap ?? sqlGenerator.DbTypeMap), sqlGenerator.ParameterNaming) : throw new ArgumentNullException(nameof(sqlGenerator));

    public RevisionHandler(ISqlGenerator<TRecord> sqlGenerator, RevisionOptions? options, IMapper mapper) : this(sqlGenerator, null, options, mapper) { }

    protected override Boolean DoRevise(TDomainEntity entity, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var command = new CommandDefinition(sqlGenerator.GenerateUpdateCommand(), GetParameters(entity), scope);

        return connection.ExecuteWrite(command, sqlGenerator.AffectedRowsRetrieval) > 0;
    }

    protected override async Task<Boolean> DoRevise(TDomainEntity entity, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var connection = scope.Connection ?? throw new CompletedTransactionException();
        var command = new CommandDefinition(sqlGenerator.GenerateUpdateCommand(), GetParameters(entity), scope, cancellationToken: cancellationToken);

        return await connection.ExecuteWriteAsync(command, sqlGenerator.AffectedRowsRetrieval) > 0;
    }

    private DynamicParameters GetParameters(TDomainEntity entity)
    {
        var record = MapToData(entity) ?? throw new RecordMappingException<TDomainEntity, TRecord>(Operation);

        return _parameters.ForUpdate(record);
    }
}
