namespace YuckQi.Data.Sql.Dapper.Exceptions;

public sealed class RecordMappingException<TDomainEntity, TRecord> : InvalidOperationException
{
    public RecordMappingException(String operation) : base(GetMessageText(operation)) { }

    private static String GetMessageText(String operation)
    {
        return $"Unable to {operation} {typeof(TDomainEntity).Name}: mapping it to {typeof(TRecord).Name} returned null. Check the mapper configuration for {typeof(TDomainEntity).Name} to {typeof(TRecord).Name}.";
    }
}
