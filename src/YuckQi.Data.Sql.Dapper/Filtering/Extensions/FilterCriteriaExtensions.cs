using System.Collections;
using System.Data;
using Dapper;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.Sql.Dapper.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    private const String LikeEscapeCharacter = "\\";

    public static IReadOnlyList<Object?> GetInValues(this FilterCriteria parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (parameter.Value is String or Byte[])
            throw new ArgumentException($"{nameof(parameter.Value)} for {nameof(FilterOperation.In)} on '{parameter.FieldName}' must be a collection of values, not a single {parameter.Value.GetType().Name}.");

        if (parameter.Value is not IEnumerable enumerable)
            throw new ArgumentException($"{nameof(parameter.Value)} must be convertible to {nameof(IEnumerable)}.");

        return enumerable.Cast<Object?>().ToArray();
    }

    public static DynamicParameters ToDynamicParameters(this IEnumerable<FilterCriteria>? parameters, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null)
    {
        var result = new DynamicParameters();

        if (parameters is null)
            return result;

        var index = 0;

        foreach (var parameter in parameters)
        {
            if (parameter.Operation == FilterOperation.In)
            {
                var values = parameter.GetInValues();

                for (var i = 0; i < values.Count; i++)
                {
                    if (values[i] is null)
                        continue;

                    AddParameter(result, FilterParameterNames.ForElement(index, i), values[i], dbTypeMap);
                }
            }
            else
            {
                AddParameter(result, FilterParameterNames.ForCriterion(index), GetBoundValue(parameter), dbTypeMap);
            }

            index++;
        }

        return result;
    }

    private static void AddParameter(DynamicParameters parameters, String name, Object? value, IReadOnlyDictionary<Type, DbType>? dbTypeMap)
    {
        if (value is null || dbTypeMap is null || ! dbTypeMap.TryGetValue(value.GetType(), out var dbType))
        {
            parameters.Add(name, value);

            return;
        }

        parameters.Add(name, ConvertToDbType(value, dbType), dbType);
    }

    private static Object ConvertToDbType(Object value, DbType dbType)
    {
        return (value, dbType) switch
        {
            (Boolean boolean, DbType.Byte) => (Byte) (boolean ? 1 : 0),
            (Boolean boolean, DbType.Int16) => (Int16) (boolean ? 1 : 0),
            (Boolean boolean, DbType.Int32) => boolean ? 1 : 0,
            (Boolean boolean, DbType.Int64) => boolean ? 1L : 0L,
            (Boolean boolean, DbType.Decimal) => boolean ? 1M : 0M,
            (DateOnly date, DbType.Date or DbType.DateTime or DbType.DateTime2) => date.ToDateTime(TimeOnly.MinValue),
            (Guid guid, DbType.Binary) => guid.ToByteArray(),
            (TimeOnly time, DbType.Time) => time.ToTimeSpan(),
            _ => value
        };
    }

    private static Object? GetBoundValue(FilterCriteria parameter)
    {
        if (parameter.Operation != FilterOperation.Contains)
            return parameter.Value;

        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value) ?? String.Empty;
        var escaped = text.Replace(LikeEscapeCharacter, LikeEscapeCharacter + LikeEscapeCharacter, StringComparison.Ordinal)
                          .Replace("%", LikeEscapeCharacter + "%", StringComparison.Ordinal)
                          .Replace("_", LikeEscapeCharacter + "_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
