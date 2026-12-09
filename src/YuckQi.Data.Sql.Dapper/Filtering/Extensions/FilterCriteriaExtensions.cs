using System.Collections;
using System.Data;
using System.Globalization;
using System.Text.Json;
using Dapper;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.Sql.Dapper.Filtering.Extensions;

public static class FilterCriteriaExtensions
{
    private static readonly FilterParameterNames ParameterNames = new();

    private const String LikeEscapeCharacter = "\\";

    public static Boolean ExceedsParameterLimit(this IEnumerable<FilterCriteria>? parameters, Int32? parameterLimit)
    {
        if (parameters is null || parameterLimit is null)
            return false;

        return parameters.Sum(t => t.Operation == FilterOperation.In ? t.GetInValues().Count(u => u is not null) : 1) > parameterLimit;
    }

    public static IReadOnlyList<Object?> GetInValues(this FilterCriteria parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (parameter.Value is String or Byte[])
            throw new ArgumentException($"{nameof(parameter.Value)} for {nameof(FilterOperation.In)} on '{parameter.FieldName}' must be a collection of values, not a single {parameter.Value.GetType().Name}.");

        if (parameter.Value is not IEnumerable enumerable)
            throw new ArgumentException($"{nameof(parameter.Value)} must be convertible to {nameof(IEnumerable)}.");

        return enumerable.Cast<Object?>().ToArray();
    }

    public static Boolean HasJsonInValues(this FilterCriteria parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (parameter.Operation != FilterOperation.In)
            return false;

        var values = parameter.GetInValues().OfType<Object>().ToList();
        if (values.Count == 0)
            return false;

        return values.All(t => t is String) || values.All(t => t is Guid) || values.All(IsInt64);
    }

    public static DynamicParameters ToDynamicParameters(this IEnumerable<FilterCriteria>? parameters, IReadOnlyDictionary<Type, DbType>? dbTypeMap = null)
    {
        return parameters.ToDynamicParameters(dbTypeMap, null);
    }

    public static DynamicParameters ToDynamicParameters(this IEnumerable<FilterCriteria>? parameters, IReadOnlyDictionary<Type, DbType>? dbTypeMap, Int32? parameterLimit)
    {
        var result = new DynamicParameters();

        if (parameters is null)
            return result;

        var map = dbTypeMap as DbTypeMap ?? new DbTypeMap(dbTypeMap ?? new Dictionary<Type, DbType>());
        var criteria = parameters as IReadOnlyCollection<FilterCriteria> ?? [.. parameters];
        var exceedsLimit = criteria.ExceedsParameterLimit(parameterLimit);

        var index = 0;

        foreach (var parameter in criteria)
        {
            if (exceedsLimit && parameter.HasJsonInValues())
            {
                result.Add(ParameterNames.ForCriterion(index), ToJson(parameter), DbType.String);
            }
            else if (parameter.Operation == FilterOperation.In)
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

    private static Boolean IsInt64(Object value)
    {
        return Type.GetTypeCode(value.GetType()) is >= TypeCode.SByte and <= TypeCode.Int64;
    }

    private static String ToJson(FilterCriteria parameter)
    {
        var values = parameter.GetInValues().OfType<Object>();

        return JsonSerializer.Serialize(values.Select(t => IsInt64(t) ? Convert.ToInt64(t, CultureInfo.InvariantCulture) : t));
    }
}
