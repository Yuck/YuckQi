using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Metadata;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.Sql.EntityFramework.Filtering.Extensions;

internal static class FilterCriteriaExtensions
{
    private static readonly MethodInfo CompareMethod = typeof(String).GetMethod(nameof(String.Compare), [typeof(String), typeof(String)]) ?? throw new MissingMethodException(nameof(String), nameof(String.Compare));

    private static readonly MethodInfo ContainsMethod = typeof(String).GetMethod(nameof(String.Contains), [typeof(String)]) ?? throw new MissingMethodException(nameof(String), nameof(String.Contains));

    private static readonly MethodInfo EnumerableContainsMethod = typeof(Enumerable).GetMethods(BindingFlags.Public | BindingFlags.Static).Single(t => t.Name == nameof(Enumerable.Contains) && t.GetParameters().Length == 2);

    public static Expression<Func<T, Boolean>> ToPredicate<T>(this IReadOnlyCollection<FilterCriteria>? criteria, IModel model)
    {
        if (criteria is null || criteria.Count == 0)
            return _ => true;

        var parameter = Expression.Parameter(typeof(T));
        var body = criteria.Select(t => ToExpression(t, parameter, model))
                           .Aggregate((Expression?) null, (t, u) => t is null ? u : Expression.AndAlso(t, u));

        return body is not null ? Expression.Lambda<Func<T, Boolean>>(body, parameter) : (_ => true);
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
            return value is String text ? Enum.Parse(type, text, true) : Enum.ToObject(type, value);

        if (type == typeof(DateTime) && value is String date)
            return ToDateTime(date);

        if (type == typeof(DateTime) && value is DateOnly day)
            return day.ToDateTime(TimeOnly.MinValue);

        if (type == typeof(DateOnly) && value is DateTime moment)
            return ToDateOnly(moment);

        if (type == typeof(DateTimeOffset) && value is DateTime instant)
            return ToDateTimeOffset(instant);

        if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(type))
            return ChangeConvertibleType(value, type);

        var converter = TypeDescriptor.GetConverter(type);
        if (! converter.CanConvertFrom(value.GetType()))
            throw new InvalidCastException();

        return converter.ConvertFrom(null, CultureInfo.InvariantCulture, value) ?? throw new InvalidCastException();
    }

    private static void EnsureNumericStorage(MemberExpression property, IModel model, String fieldName)
    {
        var type = Nullable.GetUnderlyingType(property.Type) ?? property.Type;
        if (! type.IsEnum)
            return;

        var mapped = FindModelProperty(property, model);
        if (mapped is null)
            return;

        var provider = GetProviderType(mapped);
        if (provider is null)
            return;

        var stored = Nullable.GetUnderlyingType(provider) ?? provider;
        if (stored.IsEnum || IsIntegral(stored))
            return;

        throw new NotSupportedException($"Range filters on '{fieldName}' are not supported: the enum is stored as {stored.Name}, so the database would compare {stored.Name} values instead of numbers.");
    }

    private static IReadOnlyProperty? FindModelProperty(MemberExpression property, IModel model)
    {
        var names = new List<String>();
        Expression? current = property;
        while (current is MemberExpression member)
        {
            names.Insert(0, member.Member.Name);
            current = member.Expression;
        }

        if (current is null)
            return null;

        var entityType = (IReadOnlyEntityType?) model.FindEntityType(current.Type);
        foreach (var name in names.SkipLast(1))
            entityType = entityType?.FindNavigation(name)?.TargetEntityType;

        return entityType?.FindProperty(names[^1]);
    }

    private static PropertyInfo GetProperty(Type type, String name)
    {
        var flags = BindingFlags.Public | BindingFlags.Instance;
        var exact = type.GetProperty(name, flags);
        if (exact is not null)
            return exact;

        var candidates = type.GetProperties(flags).Where(t => String.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (candidates.Count == 0)
            throw new InvalidOperationException($"Property '{name}' not found on type '{type.Name}'.");

        if (candidates.Count > 1)
            throw new InvalidOperationException($"Property '{name}' is ambiguous on type '{type.Name}'; use the exact case of one of: {String.Join(", ", candidates.Select(t => t.Name))}.");

        return candidates[0];
    }

    private static MemberExpression GetPropertyExpression(Expression parameter, String path)
    {
        var result = path.Split('.').Aggregate(parameter, (t, u) => Expression.Property(t, GetProperty(t.Type, u)));

        return (MemberExpression) result;
    }

    private static Type? GetProviderType(IReadOnlyProperty property)
    {
        var converter = property.FindTypeMapping()?.Converter ?? property.GetValueConverter();
        if (converter is not null)
            return converter.ProviderClrType;

        return property.GetProviderClrType();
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

    private static Expression ToComparisonExpression(MemberExpression property, FilterCriteria criteria, Func<Expression, Expression, Expression> compare)
    {
        var type = criteria.Value is null ? ToNullableType(property.Type) : property.Type;
        var value = ToValue(criteria.Value, type, criteria.FieldName);

        return compare(ToType(property, type), ToValueExpression(value, type));
    }

    private static Expression ToContainsExpression(MemberExpression property, Object? value)
    {
        if (value is null)
            throw new ArgumentException($"{nameof(value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? String.Empty;
        var instance = property.Type == typeof(String)
                           ? (Expression) property
                           : Expression.Call(property, nameof(ToString), Type.EmptyTypes);

        return Expression.Call(instance, ContainsMethod, ToValueExpression(text, typeof(String)));
    }

    private static DateOnly ToDateOnly(DateTime value)
    {
        if (value.TimeOfDay != TimeSpan.Zero)
            throw new InvalidCastException();

        return DateOnly.FromDateTime(value);
    }

    private static DateTime ToDateTime(String text)
    {
        var value = DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (value.Kind == DateTimeKind.Local)
            return value.ToUniversalTime();

        return value;
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
            return new DateTimeOffset(value.ToUniversalTime());

        return new DateTimeOffset(value, TimeSpan.Zero);
    }

    private static Expression ToExpression(FilterCriteria criteria, ParameterExpression parameter, IModel model)
    {
        var property = GetPropertyExpression(parameter, criteria.FieldName);

        return criteria.Operation switch
        {
            FilterOperation.Contains => ToContainsExpression(property, criteria.Value),
            FilterOperation.Equal => ToComparisonExpression(property, criteria, Expression.Equal),
            FilterOperation.GreaterThan => ToOrderingExpression(property, criteria, model, Expression.GreaterThan),
            FilterOperation.GreaterThanOrEqual => ToOrderingExpression(property, criteria, model, Expression.GreaterThanOrEqual),
            FilterOperation.In => ToInExpression(property, criteria),
            FilterOperation.LessThan => ToOrderingExpression(property, criteria, model, Expression.LessThan),
            FilterOperation.LessThanOrEqual => ToOrderingExpression(property, criteria, model, Expression.LessThanOrEqual),
            FilterOperation.NotEqual => ToComparisonExpression(property, criteria, Expression.NotEqual),
            _ => throw new NotSupportedException()
        };
    }

    private static Expression ToInExpression(MemberExpression property, FilterCriteria criteria)
    {
        var isCharacter = (Nullable.GetUnderlyingType(property.Type) ?? property.Type) == typeof(Char);
        if (criteria.Value is not IEnumerable values || criteria.Value is String && ! isCharacter)
            return ToComparisonExpression(property, criteria, Expression.Equal);

        var items = values.Cast<Object?>().ToList();
        var type = items.Any(t => t is null) ? ToNullableType(property.Type) : property.Type;
        var listType = typeof(List<>).MakeGenericType(type);
        var list = (IList) (Activator.CreateInstance(listType) ?? throw new InvalidOperationException());
        foreach (var item in items)
            list.Add(ToValue(item, type, criteria.FieldName));

        return Expression.Call(EnumerableContainsMethod.MakeGenericMethod(type), ToValueExpression(list, listType), ToType(property, type));
    }

    private static Type ToNullableType(Type type)
    {
        if (CanBeNull(type))
            return type;

        return typeof(Nullable<>).MakeGenericType(type);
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

    private static Object? ToOrderableValue(Object? value, Type type)
    {
        if (value is not Enum)
            return value;

        return Convert.ChangeType(value, Nullable.GetUnderlyingType(type) ?? type, CultureInfo.InvariantCulture);
    }

    private static Expression ToOrderingExpression(MemberExpression property, FilterCriteria criteria, IModel model, Func<Expression, Expression, Expression> compare)
    {
        EnsureNumericStorage(property, model, criteria.FieldName);

        var type = criteria.Value is null ? ToNullableType(property.Type) : property.Type;
        var orderable = ToOrderableType(type);
        var value = ToOrderableValue(ToValue(criteria.Value, type, criteria.FieldName), orderable);

        if (orderable == typeof(String))
            return value is null ? Expression.Constant(false) : compare(Expression.Call(CompareMethod, property, ToValueExpression(value, orderable)), Expression.Constant(0));

        try
        {
            return compare(ToType(property, orderable), ToValueExpression(value, orderable));
        }
        catch (InvalidOperationException exception)
        {
            throw new ArgumentException($"Range filters on '{criteria.FieldName}' are not supported: {(Nullable.GetUnderlyingType(type) ?? type).Name} values have no order.", exception);
        }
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

    private static Expression ToValueExpression(Object? value, Type type)
    {
        if (value is null)
            return Expression.Constant(null, type);

        var box = Activator.CreateInstance(typeof(StrongBox<>).MakeGenericType(type), value) ?? throw new InvalidOperationException();

        return Expression.Field(Expression.Constant(box), nameof(StrongBox<Object>.Value));
    }
}
