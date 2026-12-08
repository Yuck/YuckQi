using System.Collections;
using System.Data;
using System.Globalization;
using Dapper;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.Sql.Dapper.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    private static readonly FilterParameterNames ParameterNames = new();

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

        var map = dbTypeMap as DbTypeMap ?? new DbTypeMap(dbTypeMap ?? new Dictionary<Type, DbType>());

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

                    map.Add(result, ParameterNames.ForElement(index, i), values[i]);
                }
            }
            else if (parameter.Value is not null || parameter.Operation == FilterOperation.Contains)
            {
                map.Add(result, ParameterNames.ForCriterion(index), GetBoundValue(parameter));
            }

            index++;
        }

        return result;
    }

    private static Object? GetBoundValue(FilterCriteria parameter)
    {
        if (parameter.Operation != FilterOperation.Contains)
            return parameter.Value;

        if (parameter.Value is null)
            throw new ArgumentException($"{nameof(parameter.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? String.Empty;
        var escaped = text.Replace(LikeEscapeCharacter, LikeEscapeCharacter + LikeEscapeCharacter, StringComparison.Ordinal)
                          .Replace("%", LikeEscapeCharacter + "%", StringComparison.Ordinal)
                          .Replace("_", LikeEscapeCharacter + "_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
