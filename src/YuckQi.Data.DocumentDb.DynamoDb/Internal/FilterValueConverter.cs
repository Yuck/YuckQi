using System.Globalization;
using System.Reflection;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.Util;

namespace YuckQi.Data.DocumentDb.DynamoDb.Internal;

internal sealed class FilterValueConverter(DynamoDBEntryConversion conversion, IReadOnlyDictionary<Type, IPropertyConverter> converters)
{
    public DynamoDBEntry ToEntry(String fieldName, AttributePath path, Object? value)
    {
        if (value is null)
            return DynamoDBNull.Null;
        if (value is DynamoDBEntry entry)
            return entry;

        var typed = ToPropertyType(path.Property, value);

        if (path.Names.Count == 1 && typed is DateTime moment && ToEpoch(path.Property, moment) is { } epoch)
            return epoch;

        var converter = GetConverter(path.Property, typed);
        if (converter is not null)
            return converter.ToEntry(typed);

        try
        {
            return conversion.ConvertToEntry(typed.GetType(), typed);
        }
        catch (InvalidOperationException exception)
        {
            throw new NotSupportedException($"The filter on '{fieldName}' uses a {value.GetType().Name} value, which cannot be converted to a DynamoDB attribute value.", exception);
        }
    }

    private static Type? GetPropertyType(PropertyInfo? property)
    {
        if (property is null)
            return null;

        return Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
    }

    private IPropertyConverter? GetConverter(PropertyInfo? property, Object value)
    {
        var type = property?.GetCustomAttributes<DynamoDBPropertyAttribute>(true).Select(t => t.Converter).FirstOrDefault(t => t is not null);
        if (type is not null && GetPropertyType(property)?.IsInstanceOfType(value) == true)
            return Activator.CreateInstance(type) as IPropertyConverter;

        return converters.GetValueOrDefault(value.GetType());
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
            return new DateTimeOffset(value.ToUniversalTime());

        return new DateTimeOffset(value, TimeSpan.Zero);
    }

    private static DynamoDBEntry? ToEpoch(PropertyInfo? property, DateTime value)
    {
        if (property is null || ! property.GetCustomAttributes<DynamoDBPropertyAttribute>(true).Any(t => t.StoreAsEpochLong))
            return null;

        var seconds = Convert.ToInt64(AWSSDKUtils.ConvertToUnixEpochSecondsDouble(value));

        return new Primitive(seconds.ToString(CultureInfo.InvariantCulture), true);
    }

    private static Object ToPropertyType(PropertyInfo? property, Object value)
    {
        var type = GetPropertyType(property);
        if (type is null || type.IsInstanceOfType(value))
            return value;

        if (type == typeof(DateTime) && value is DateTimeOffset offset)
            return offset.UtcDateTime;
        if (type == typeof(DateTimeOffset) && value is DateTime moment)
            return ToDateTimeOffset(moment);
        if (type.IsEnum && value is String name && Enum.TryParse(type, name, true, out var parsed) && parsed is not null)
            return parsed;
        if (type.IsEnum && value is (Byte or SByte or Int16 or UInt16 or Int32 or UInt32 or Int64 or UInt64))
            return Enum.ToObject(type, value);

        return value;
    }
}
