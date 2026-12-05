namespace YuckQi.Data.DocumentDb.RavenDb.Handlers.Read.Options;

public class QueryOptions(Boolean waitForNonStaleResults = false, TimeSpan? waitForNonStaleResultsTimeout = null)
{
    public Boolean WaitForNonStaleResults { get; } = waitForNonStaleResults;

    public TimeSpan? WaitForNonStaleResultsTimeout { get; } = waitForNonStaleResultsTimeout;
}
