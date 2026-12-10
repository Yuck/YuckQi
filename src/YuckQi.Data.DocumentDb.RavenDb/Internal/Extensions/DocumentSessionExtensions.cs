using System.Reflection;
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

        using var json = operations.JsonConverter.ToBlittable(document, null);

        var copy = operations.Conventions.Serialization.DeserializeEntityFromBlittable(document.GetType(), json);

        SetIdentity(copy, id, operations.Conventions.GetIdentityProperty(copy.GetType()));

        return (TDocument) copy;
    }

    public static List<TDocument> ToUntracked<TDocument>(this IAsyncDocumentSession session, IEnumerable<TDocument> documents)
    {
        return documents.Select(t => ToUntracked(session, t) ?? t).ToList();
    }

    private static void SetIdentity(Object document, String id, MemberInfo? member)
    {
        if (member is PropertyInfo { CanWrite: true } property)
            property.SetValue(document, id);
        else if (member is FieldInfo field)
            field.SetValue(document, id);
    }
}
