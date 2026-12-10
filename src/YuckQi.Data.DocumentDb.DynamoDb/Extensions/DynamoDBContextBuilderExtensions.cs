using Amazon.DynamoDBv2.DataModel;
using YuckQi.Data.DocumentDb.DynamoDb.Converters;

namespace YuckQi.Data.DocumentDb.DynamoDb.Extensions;

public static class DynamoDBContextBuilderExtensions
{
    public static IDynamoDBContextBuilder AddDateTimeOffsetConverter(this IDynamoDBContextBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var converter = new DateTimeOffsetConverter();

        return builder.AddDefaultConverter(typeof(DateTimeOffset), converter).AddDefaultConverter(typeof(DateTimeOffset?), converter);
    }
}
