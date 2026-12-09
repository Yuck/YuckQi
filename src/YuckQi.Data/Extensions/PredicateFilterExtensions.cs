using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.Extensions;

public static class PredicateFilterExtensions
{
    public static IReadOnlyCollection<FilterExpression<TDomainEntity>> ToFilterExpressions<TDomainEntity>(this Expression<Func<TDomainEntity, Boolean>> predicate)
    {
        return [.. Collect<TDomainEntity>(predicate.Body, predicate.Parameters.First())];
    }

    private static Object? CoerceToMember(Object? value, Type memberType)
    {
        if (value is null)
            return null;

        var type = Nullable.GetUnderlyingType(memberType) ?? memberType;

        if (type.IsInstanceOfType(value) || ! IsIntegral(value.GetType()))
            return value;
        if (! type.IsEnum && type != typeof(Char) && ! IsIntegral(type))
            return value;

        try
        {
            var converted = Convert.ChangeType(value, type.IsEnum ? Enum.GetUnderlyingType(type) : type, CultureInfo.InvariantCulture);

            return type.IsEnum ? Enum.ToObject(type, converted) : converted;
        }
        catch (OverflowException)
        {
            return value;
        }
    }

    private static IEnumerable<FilterExpression<TDomainEntity>> Collect<TDomainEntity>(Expression expression, ParameterExpression parameter)
    {
        if (expression is BinaryExpression { NodeType: ExpressionType.AndAlso } binary)
            return Collect<TDomainEntity>(binary.Left, parameter).Concat(Collect<TDomainEntity>(binary.Right, parameter));

        if (expression is BinaryExpression comparison)
            return [ToComparisonFilter<TDomainEntity>(comparison, parameter)];

        if (expression is MethodCallExpression methodCall)
            return [ToMethodCallFilter<TDomainEntity>(methodCall, parameter)];

        if (IsBooleanMember(expression))
            return [ToBooleanFilter<TDomainEntity>(expression, true, parameter)];

        if (expression is UnaryExpression { NodeType: ExpressionType.Not } negation && IsBooleanMember(negation.Operand))
            return [ToBooleanFilter<TDomainEntity>(negation.Operand, false, parameter)];

        throw new NotSupportedException($"Expression of type '{expression.NodeType}' is not supported.");
    }

    private static Object? Compile(Expression expression)
    {
        var lambda = Expression.Lambda<Func<Object?>>(Expression.Convert(expression, typeof(Object)));

        return lambda.Compile(preferInterpretation: true)();
    }

    private static Object? Evaluate(Expression expression)
    {
        if (expression is ConstantExpression constant)
            return constant.Value;

        if (expression is UnaryExpression { NodeType: ExpressionType.Convert } unary && Nullable.GetUnderlyingType(unary.Type) == unary.Operand.Type)
            return Evaluate(unary.Operand);

        if (expression is MemberExpression member)
            return EvaluateMember(member);

        return Compile(expression);
    }

    private static Object? EvaluateInstance(Expression? instance)
    {
        if (instance is null)
            return null;

        return Evaluate(instance);
    }

    private static Object? EvaluateMember(MemberExpression member)
    {
        var instance = EvaluateInstance(member.Expression);

        if (member.Expression is not null && instance is null)
            return Compile(Expression.MakeMemberAccess(Expression.Constant(null, member.Expression.Type), member.Member));

        return member.Member switch
        {
            FieldInfo field => field.GetValue(instance),
            PropertyInfo property => property.GetValue(instance),
            _ => Compile(member)
        };
    }

    private static Object? GetDefaultComparer(Type comparerType)
    {
        if (! comparerType.IsGenericType)
            return null;

        var definition = comparerType.GetGenericTypeDefinition();
        if (definition == typeof(IComparer<>))
            return typeof(Comparer<>).MakeGenericType(comparerType.GenericTypeArguments).GetProperty(nameof(Comparer<Object>.Default))?.GetValue(null);
        if (definition == typeof(IEqualityComparer<>))
            return typeof(EqualityComparer<>).MakeGenericType(comparerType.GenericTypeArguments).GetProperty(nameof(EqualityComparer<Object>.Default))?.GetValue(null);

        return null;
    }

    private static Expression GetMember(Expression expression, ParameterExpression parameter)
    {
        var member = expression.RemoveConversions();

        if (! member.IsMemberPathOf(parameter))
            throw new NotSupportedException($"Expression '{expression}' must be a chain of properties or fields on '{parameter.Name}', such as '{parameter.Name}.Name' or '{parameter.Name}.Address.City'.");

        return member;
    }

    private static FilterOperation GetOperation(ExpressionType type)
    {
        return type switch
        {
            ExpressionType.Equal => FilterOperation.Equal,
            ExpressionType.NotEqual => FilterOperation.NotEqual,
            ExpressionType.GreaterThan => FilterOperation.GreaterThan,
            ExpressionType.GreaterThanOrEqual => FilterOperation.GreaterThanOrEqual,
            ExpressionType.LessThan => FilterOperation.LessThan,
            ExpressionType.LessThanOrEqual => FilterOperation.LessThanOrEqual,
            _ => throw new NotSupportedException($"Expression type '{type}' is not supported.")
        };
    }

    private static Boolean HasCustomComparer(IEnumerable values)
    {
        var type = values.GetType();
        var property = type.GetProperty(nameof(HashSet<Object>.Comparer)) ?? type.GetProperty(nameof(ImmutableHashSet<Object>.KeyComparer));
        if (property is null)
            return false;

        var expected = GetDefaultComparer(property.PropertyType);
        if (expected is null)
            return false;

        var comparer = property.GetValue(values);
        if (comparer is null || comparer.Equals(StringComparer.Ordinal))
            return false;

        return ! comparer.Equals(expected);
    }

    private static Boolean IsBooleanMember(Expression expression)
    {
        return expression.Type == typeof(Boolean) && expression.RemoveConversions() is MemberExpression;
    }

    private static Boolean IsCollectionContains(MethodCallExpression methodCall)
    {
        if (methodCall.Method.Name != nameof(Enumerable.Contains))
            return false;
        if (methodCall.Object is not null)
            return methodCall.Arguments.Count == 1 && typeof(IEnumerable).IsAssignableFrom(methodCall.Object.Type) && ! typeof(IDictionary).IsAssignableFrom(methodCall.Method.DeclaringType);
        if (methodCall.Method.DeclaringType != typeof(Enumerable) && methodCall.Method.DeclaringType != typeof(MemoryExtensions))
            return false;
        if (methodCall.Arguments.Count == 3)
            return methodCall.Arguments[2] is ConstantExpression { Value: null };

        return methodCall.Arguments.Count == 2;
    }

    private static Boolean IsIntegral(Type type)
    {
        if (type.IsEnum)
            return false;

        return Type.GetTypeCode(type) is TypeCode.SByte or TypeCode.Byte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64;
    }

    private static Boolean IsStringContains(MethodCallExpression methodCall)
    {
        return methodCall.Object is not null && methodCall.Method.DeclaringType == typeof(String) && methodCall.Method.Name == nameof(String.Contains) && methodCall.Arguments.Count == 1;
    }

    private static FilterOperation Mirror(FilterOperation operation)
    {
        return operation switch
        {
            FilterOperation.GreaterThan => FilterOperation.LessThan,
            FilterOperation.GreaterThanOrEqual => FilterOperation.LessThanOrEqual,
            FilterOperation.LessThan => FilterOperation.GreaterThan,
            FilterOperation.LessThanOrEqual => FilterOperation.GreaterThanOrEqual,
            _ => operation
        };
    }

    private static Expression RemoveSpanConversion(Expression expression)
    {
        return expression switch
        {
            MethodCallExpression { Method.IsSpecialName: true, Method.Name: "op_Implicit", Arguments.Count: 1 } conversion => conversion.Arguments[0],
            UnaryExpression { NodeType: ExpressionType.Convert } conversion when conversion.Type.IsByRefLike => conversion.Operand,
            _ => expression
        };
    }

    private static FilterExpression<TDomainEntity> ToBooleanFilter<TDomainEntity>(Expression expression, Boolean value, ParameterExpression parameter)
    {
        var member = GetMember(expression, parameter);

        return new FilterExpression<TDomainEntity>(ToLambda<TDomainEntity>(member, parameter), FilterOperation.Equal, value);
    }

    private static FilterExpression<TDomainEntity> ToComparisonFilter<TDomainEntity>(BinaryExpression comparison, ParameterExpression parameter)
    {
        var operation = GetOperation(comparison.NodeType);
        var isLeftMember = comparison.Left.HasReferenceTo(parameter);
        var isRightMember = comparison.Right.HasReferenceTo(parameter);

        if (isLeftMember == isRightMember)
            throw new NotSupportedException($"Comparison '{comparison}' must be between a member of '{parameter.Name}' and a value that does not depend on '{parameter.Name}'.");

        if (isLeftMember)
            return ToFilter<TDomainEntity>(comparison.Left, operation, comparison.Right, parameter);

        return ToFilter<TDomainEntity>(comparison.Right, Mirror(operation), comparison.Left, parameter);
    }

    private static FilterExpression<TDomainEntity> ToContainsFilter<TDomainEntity>(Expression instance, Expression argument, ParameterExpression parameter)
    {
        if (argument.HasReferenceTo(parameter))
            throw new NotSupportedException($"The argument of 'Contains' on '{instance}' must be a value that does not depend on '{parameter.Name}'.");

        var member = GetMember(instance, parameter);
        var value = Evaluate(argument);

        if (value is null)
            throw new ArgumentException($"{nameof(FilterExpression<TDomainEntity>.Value)} is required for {nameof(FilterOperation.Contains)}.");

        var text = value is Char character ? character.ToString() : value;

        return new FilterExpression<TDomainEntity>(ToLambda<TDomainEntity>(member, parameter), FilterOperation.Contains, text);
    }

    private static FilterExpression<TDomainEntity> ToFilter<TDomainEntity>(Expression memberSide, FilterOperation operation, Expression valueSide, ParameterExpression parameter)
    {
        var member = GetMember(memberSide, parameter);
        var value = CoerceToMember(Evaluate(valueSide), member.Type);

        return new FilterExpression<TDomainEntity>(ToLambda<TDomainEntity>(member, parameter), operation, value);
    }

    private static FilterExpression<TDomainEntity> ToInFilter<TDomainEntity>(Expression source, Expression item, ParameterExpression parameter)
    {
        if (source.HasReferenceTo(parameter))
            throw new NotSupportedException($"The collection '{source}' must be a value that does not depend on '{parameter.Name}'.");

        var member = GetMember(item, parameter);

        if (Evaluate(RemoveSpanConversion(source)) is not IEnumerable values)
            throw new ArgumentException($"{nameof(FilterExpression<TDomainEntity>.Value)} is required for {nameof(FilterOperation.In)}.");

        if (HasCustomComparer(values))
            throw new NotSupportedException($"The collection '{source}' has its own comparer, which {nameof(FilterOperation.In)} cannot apply.");

        var items = values.Cast<Object?>().Select(t => CoerceToMember(t, member.Type)).ToArray();

        return new FilterExpression<TDomainEntity>(ToLambda<TDomainEntity>(member, parameter), FilterOperation.In, items);
    }

    private static Expression<Func<TDomainEntity, Object>> ToLambda<TDomainEntity>(Expression member, ParameterExpression parameter)
    {
        var converted = Expression.Convert(member, typeof(Object));

        return Expression.Lambda<Func<TDomainEntity, Object>>(converted, parameter);
    }

    private static FilterExpression<TDomainEntity> ToMethodCallFilter<TDomainEntity>(MethodCallExpression methodCall, ParameterExpression parameter)
    {
        if (methodCall.Object is not null && IsStringContains(methodCall))
            return ToContainsFilter<TDomainEntity>(methodCall.Object, methodCall.Arguments[0], parameter);

        if (! IsCollectionContains(methodCall))
            throw new NotSupportedException($"Expression of type '{methodCall.NodeType}' is not supported.");

        if (methodCall.Object is not null)
            return ToInFilter<TDomainEntity>(methodCall.Object, methodCall.Arguments[0], parameter);

        return ToInFilter<TDomainEntity>(methodCall.Arguments[0], methodCall.Arguments[1], parameter);
    }
}
