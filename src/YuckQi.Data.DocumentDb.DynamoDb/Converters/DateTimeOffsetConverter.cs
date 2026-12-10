using System.Globalization;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;

namespace YuckQi.Data.DocumentDb.DynamoDb.Converters;

public sealed class DateTimeOffsetConverter : IPropertyConverter
{
    private const String Format = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

    public Object? FromEntry(DynamoDBEntry? entry)
    {
        if (entry is null or DynamoDBNull)
            return null;

        return DateTimeOffset.Parse(entry.AsString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }

    public DynamoDBEntry ToEntry(Object? value)
    {
        if (value is null)
            return DynamoDBNull.Null;
        if (value is not DateTimeOffset moment)
            throw new ArgumentException($"A {value.GetType().Name} value cannot be stored as a {nameof(DateTimeOffset)}.", nameof(value));

        return new Primitive(moment.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
    }
}
