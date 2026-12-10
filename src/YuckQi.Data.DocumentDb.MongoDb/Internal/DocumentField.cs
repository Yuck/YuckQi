using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace YuckQi.Data.DocumentDb.MongoDb.Internal;

internal sealed class DocumentField(String elementPath, String path, IBsonSerializer? serializer)
{
    private const String MomentElementName = "DateTime";

    private readonly Type? _type = serializer is null ? null : Nullable.GetUnderlyingType(serializer.ValueType) ?? serializer.ValueType;

    public String ComparisonPath => IsMomentDocument() ? $"{path}.{MomentElementName}" : path;

    public String ElementPath => elementPath;

    public String Path => path;

    public Object? ToValue(Object? value)
    {
        if (_type == typeof(DateTime) && value is DateTimeOffset offset)
            return offset.UtcDateTime;
        if (_type == typeof(DateTimeOffset) && value is DateTime moment)
            return ToMoment(ToDateTimeOffset(moment));
        if (_type == typeof(DateTimeOffset) && value is DateTimeOffset instant)
            return ToMoment(instant);

        return value;
    }

    private Boolean IsMomentDocument()
    {
        if (_type != typeof(DateTimeOffset))
            return false;

        var inner = serializer is IChildSerializerConfigurable nullable ? nullable.ChildSerializer : serializer;

        return inner is IRepresentationConfigurable { Representation: BsonType.Document };
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
            return new DateTimeOffset(value.ToUniversalTime());

        return new DateTimeOffset(value, TimeSpan.Zero);
    }

    private Object ToMoment(DateTimeOffset value)
    {
        if (IsMomentDocument())
            return value.UtcDateTime;

        return value;
    }
}
