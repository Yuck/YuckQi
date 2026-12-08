using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.MemDb.Filtering.Internal.Extensions;

internal static class FilterCriteriaExtensions
{
    private static readonly MethodInfo ContainsMethod = typeof(String).GetMethod(nameof(String.Contains), [typeof(String), typeof(StringComparison)]) ?? throw new MissingMethodException(nameof(String), nameof(String.Contains));

    private static readonly MethodInfo EqualsMethod = typeof(Object).GetMethod(nameof(Object.Equals), [typeof(Object), typeof(Object)]) ?? throw new MissingMethodException(nameof(Object), nameof(Object.Equals));

    private static readonly MethodInfo ToStringMethod = typeof(Convert).GetMethod(nameof(Convert.ToString), [typeof(Object), typeof(IFormatProvider)]) ?? throw new MissingMethodException(nameof(Convert), nameof(Convert.ToString));

    public static Func<T, Boolean> ToPredicate<T>(this IReadOnlyCollection<FilterCriteria> criteria, StringComparison comparison)
    {
        if (criteria.Count == 0)
            return _ => true;

        var parameter = Expression.Parameter(typeof(T));
        var body = criteria.Select(t => ToExpression(t, parameter, comparison)).Aggregate(Expression.AndAlso);

        return Expression.Lambda<Func<T, Boolean>>(body, parameter).Compile();
    }

    private static Boolean CanBeNull(Type type)
    {
        if (! type.IsValueType)
            return true;

        return Nullable.GetUnderlyingType(type) is not null;
    }

    private static Object ChangeConvertibleType(Object value, Type type)
    {
        if (IsIntegral(type) && ! IsWhole(value))
            throw new InvalidCastException();

        return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
    }

    private static Object ChangeType(Object value, Type type)
    {
        if (type.IsEnum)
            return value is String text ? Enum.Parse(type, text, true) : Enum.ToObject(type, ChangeConvertibleType(value, Enum.GetUnderlyingType(type)));

        if (type == typeof(DateTime) && value is String date)
            return ToDateTime(date);

        if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(type))
            return ChangeConvertibleType(value, type);

        var converter = TypeDescriptor.GetConverter(type);
        if (! converter.CanConvertFrom(value.GetType()))
            throw new InvalidCastException();

        return converter.ConvertFrom(null, CultureInfo.InvariantCulture, value) ?? throw new InvalidCastException();
    }

    private static PropertyInfo GetProperty(Type type, String name)
    {
        var flags = BindingFlags.Public | BindingFlags.Instance;
        var property = type.GetProperty(name, flags) ?? type.GetProperty(name, flags | BindingFlags.IgnoreCase);
        if (property is null)
            throw new ArgumentException($"'{name}' is not a public property of {type.Name}.");

        return property;
    }

    private static Boolean HasNullableIntermediate(Expression parameter, IReadOnlyList<String> path)
    {
        var instance = parameter;
        for (var i = 0; i < path.Count - 1; i++)
        {
            instance = ToMember(instance, path[i]);
            if (CanBeNull(instance.Type))
                return true;
        }

        return false;
    }

    private static Boolean IsCollection(Type type)
    {
        return type != typeof(String) && typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static Boolean IsIntegral(Type type)
    {
        return Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64;
    }

    private static Boolean IsWhole(Object value)
    {
        return value switch
        {
            Decimal number => number == Decimal.Truncate(number),
            Double number => number == Math.Truncate(number),
            Single number => number == MathF.Truncate(number),
            _ => true
        };
    }

    private static Expression ToComparisonExpression(Expression member, FilterCriteria criteria, Func<Expression, Expression, Expression> compare)
    {
        var type = criteria.Value is null ? ToNullableType(member.Type) : member.Type;
        var value = ToValue(criteria.Value, type, criteria.FieldName);

        return compare(ToType(member, type), Expression.Constant(value, type));
    }

    private static Expression ToContainsExpression(Expression member, FilterCriteria criteria, StringComparison comparison)
    {
        if (criteria.Value is null)
            throw new ArgumentException($"{nameof(criteria.Value)} is required for {nameof(FilterOperation.Contains)}.");
        if (IsCollection(criteria.Value.GetType()))
            throw new ArgumentException($"The {nameof(FilterOperation.Contains)} filter on '{criteria.FieldName}' needs a single value, not a collection.");
        if (IsCollection(member.Type))
            throw new ArgumentException($"'{criteria.FieldName}' is a collection, which {nameof(FilterOperation.Contains)} does not support.");

        var text = Expression.Constant(Convert.ToString(criteria.Value, CultureInfo.InvariantCulture) ?? String.Empty);
        var instance = member.Type == typeof(String) ? member : Expression.Coalesce(Expression.Call(ToStringMethod, ToType(member, typeof(Object)), Expression.Constant(CultureInfo.InvariantCulture)), Expression.Constant(String.Empty));
        var contains = Expression.Call(instance, ContainsMethod, text, Expression.Constant(comparison));
        if (! CanBeNull(member.Type))
            return contains;

        return Expression.AndAlso(Expression.Not(ToIsNullExpression(member)), contains);
    }

    private static DateTime ToDateTime(String text)
    {
        var value = DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (value.Kind == DateTimeKind.Local)
            return value.ToUniversalTime();

        return value;
    }

    private static Expression ToEqualExpression(Expression left, Expression right)
    {
        if (! UsesEqualsMethod(left.Type))
            return Expression.Equal(left, right);

        return Expression.Call(EqualsMethod, ToType(left, typeof(Object)), ToType(right, typeof(Object)));
    }

    private static Expression ToExpression(FilterCriteria criteria, ParameterExpression parameter, StringComparison comparison)
    {
        var member = ToMemberExpression(parameter, criteria.FieldName);

        return criteria.Operation switch
        {
            FilterOperation.Contains => ToContainsExpression(member, criteria, comparison),
            FilterOperation.Equal => ToComparisonExpression(member, criteria, ToEqualExpression),
            FilterOperation.GreaterThan => ToOrderingExpression(member, criteria, Expression.GreaterThan),
            FilterOperation.GreaterThanOrEqual => ToOrderingExpression(member, criteria, Expression.GreaterThanOrEqual),
            FilterOperation.In => ToInExpression(member, criteria),
            FilterOperation.LessThan => ToOrderingExpression(member, criteria, Expression.LessThan),
            FilterOperation.LessThanOrEqual => ToOrderingExpression(member, criteria, Expression.LessThanOrEqual),
            FilterOperation.NotEqual => ToComparisonExpression(member, criteria, ToNotEqualExpression),
            _ => throw new NotSupportedException()
        };
    }

    private static Expression ToInExpression(Expression member, FilterCriteria criteria)
    {
        var isCharacter = (Nullable.GetUnderlyingType(member.Type) ?? member.Type) == typeof(Char);
        if (criteria.Value is not IEnumerable values || criteria.Value is String && ! isCharacter)
            return ToComparisonExpression(member, criteria, ToEqualExpression);

        var items = values.Cast<Object?>().ToArray();
        var type = items.Any(t => t is null) ? ToNullableType(member.Type) : member.Type;
        var array = Array.CreateInstance(type, items.Length);
        for (var i = 0; i < items.Length; i++)
            array.SetValue(ToValue(items[i], type, criteria.FieldName), i);

        var setType = typeof(HashSet<>).MakeGenericType(type);
        var set = Activator.CreateInstance(setType, array) ?? throw new InvalidOperationException();
        var contains = setType.GetMethod(nameof(HashSet<Object>.Contains), [type]) ?? throw new MissingMethodException(setType.Name, nameof(HashSet<Object>.Contains));

        return Expression.Call(Expression.Constant(set), contains, ToType(member, type));
    }

    private static Expression ToIsNullExpression(Expression instance)
    {
        if (instance.Type.IsValueType)
            return Expression.Equal(instance, Expression.Constant(null, instance.Type));

        return Expression.ReferenceEqual(instance, Expression.Constant(null, instance.Type));
    }

    private static Expression ToMember(Expression instance, String name)
    {
        var target = Nullable.GetUnderlyingType(instance.Type) is null ? instance : Expression.Property(instance, nameof(Nullable<Int32>.Value));

        return Expression.Property(target, GetProperty(target.Type, name));
    }

    private static Expression ToMemberExpression(ParameterExpression parameter, String fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);

        var path = fieldName.Split('.');
        var leaf = path.Aggregate((Expression) parameter, ToMember);
        if (path.Length == 1)
            return leaf;

        var type = HasNullableIntermediate(parameter, path) ? ToNullableType(leaf.Type) : leaf.Type;

        return ToNullSafeMember(parameter, path, 0, type);
    }

    private static Expression ToNotEqualExpression(Expression left, Expression right)
    {
        if (! UsesEqualsMethod(left.Type))
            return Expression.NotEqual(left, right);

        return Expression.Not(ToEqualExpression(left, right));
    }

    private static Type ToNullableType(Type type)
    {
        if (CanBeNull(type))
            return type;

        return typeof(Nullable<>).MakeGenericType(type);
    }

    private static Expression ToNullSafeMember(Expression instance, IReadOnlyList<String> path, Int32 index, Type type)
    {
        if (index == path.Count)
            return ToType(instance, type);

        var value = ToNullSafeMember(ToMember(instance, path[index]), path, index + 1, type);
        if (instance is ParameterExpression || ! CanBeNull(instance.Type))
            return value;

        return Expression.Condition(ToIsNullExpression(instance), Expression.Constant(null, type), value);
    }

    private static Type ToOrderableType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        var target = underlying ?? type;
        if (! target.IsEnum)
            return type;

        var integral = Enum.GetUnderlyingType(target);

        return underlying is null ? integral : typeof(Nullable<>).MakeGenericType(integral);
    }

    private static Expression ToOrderingExpression(Expression member, FilterCriteria criteria, Func<Expression, Expression, Expression> compare)
    {
        return ToComparisonExpression(member, criteria, (left, right) =>
        {
            var type = ToOrderableType(left.Type);

            return compare(ToType(left, type), ToType(right, type));
        });
    }

    private static Expression ToType(Expression expression, Type type)
    {
        if (expression.Type == type)
            return expression;

        return Expression.Convert(expression, type);
    }

    private static Object? ToValue(Object? value, Type type, String fieldName)
    {
        if (value is null)
            return null;

        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (target.IsInstanceOfType(value))
            return value;

        try
        {
            return ChangeType(value, target);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or InvalidCastException or NotSupportedException or OverflowException)
        {
            throw new ArgumentException($"The filter value '{value}' on '{fieldName}' cannot be converted to {target.Name}.", exception);
        }
    }

    private static Boolean UsesEqualsMethod(Type type)
    {
        return type == typeof(Object) || type.IsInterface;
    }
}
