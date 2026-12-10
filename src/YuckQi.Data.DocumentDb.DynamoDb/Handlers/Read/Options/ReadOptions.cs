namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read.Options;

public class ReadOptions(Boolean consistentRead = false, Boolean allowUnmappedFields = false)
{
    public Boolean AllowUnmappedFields { get; } = allowUnmappedFields;

    public Boolean ConsistentRead { get; } = consistentRead;
}
