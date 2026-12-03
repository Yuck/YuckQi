namespace YuckQi.Data.DocumentDb.MongoDb.Exceptions;

public sealed class DocumentMappingException<TDomainEntity, TDocument> : InvalidOperationException
{
    public DocumentMappingException(String operation) : base(GetMessageText(operation, $"mapping to {typeof(TDocument).Name} did not return a document for every entity")) { }

    public DocumentMappingException(String operation, Object? entityIdentifier, Object? documentIdentifier) : base(GetMessageText(operation, $"mapping the entity with identifier '{entityIdentifier}' to {typeof(TDocument).Name} gave a document with identifier '{documentIdentifier}'")) { }

    private static String GetMessageText(String operation, String problem)
    {
        return $"Unable to {operation} {typeof(TDomainEntity).Name}: {problem}. Check the mapper configuration for {typeof(TDomainEntity).Name} to {typeof(TDocument).Name}.";
    }
}
