using System.Data;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.Abstract.Interfaces;

public interface ISqlGenerator
{
    IReadOnlyDictionary<Type, DbType> DbTypeMap { get; }

    GeneratedKeyRetrieval GeneratedKeyRetrieval { get; }

    ParameterNaming ParameterNaming { get; }

    String GenerateCountQuery(IReadOnlyCollection<FilterCriteria> parameters);

    String GenerateDeleteCommand();

    String GenerateGetByKeyQuery();

    String GenerateGetQuery(IReadOnlyCollection<FilterCriteria>? parameters);

    String GenerateInsertCommand();

    String GenerateSearchQuery(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort);

    String GenerateUpdateCommand();
}
