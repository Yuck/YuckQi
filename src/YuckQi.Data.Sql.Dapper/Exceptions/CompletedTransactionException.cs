namespace YuckQi.Data.Sql.Dapper.Exceptions;

public sealed class CompletedTransactionException : InvalidOperationException
{
    public CompletedTransactionException() : base("The transaction has no connection; it has already been committed or rolled back.") { }
}
