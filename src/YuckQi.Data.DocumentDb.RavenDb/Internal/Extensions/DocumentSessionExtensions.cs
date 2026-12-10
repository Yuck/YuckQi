using Raven.Client.Documents.Session;

namespace YuckQi.Data.DocumentDb.RavenDb.Internal.Extensions;

internal static class DocumentSessionExtensions
{
    public static TDocument? ToUntracked<TDocument>(this IAsyncDocumentSession session, TDocument? document)
    {
        if (document is null || session.Advanced is not InMemoryDocumentSessionOperations operations)
            return document;

        var id = operations.GetDocumentId(document);
        if (id is null)
            return document;

        var json = operations.JsonConverter.ToBlittable(document, null);

        return (TDocument) operations.JsonConverter.FromBlittable(document.GetType(), ref json, id, false);
    }

    public static List<TDocument> ToUntracked<TDocument>(this IAsyncDocumentSession session, IEnumerable<TDocument> documents)
    {
        return documents.Select(t => ToUntracked(session, t) ?? t).ToList();
    }
}
