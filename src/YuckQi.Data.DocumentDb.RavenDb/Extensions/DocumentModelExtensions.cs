using System.Collections.Concurrent;
using System.Reflection;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;
using YuckQi.Data.DocumentDb.RavenDb.Internal;

namespace YuckQi.Data.DocumentDb.RavenDb.Extensions;

public static class DocumentModelExtensions
{
    private static readonly ConcurrentDictionary<Type, CollectionAttribute?> CollectionAttributeByType = new ();
    private static readonly ConcurrentDictionary<Type, DatabaseAttribute?> DatabaseAttributeByType = new ();
    private static readonly DocumentConventions DefaultConventions = new ();
    private static readonly IdentifierConverter IdentifierConverter = new ();

    public static String? GetCollectionName(this Type? type)
    {
        if (type is null)
            return null;

        var attribute = GetCollectionAttribute(type);
        if (attribute is not null)
            return attribute.Name;

        return DocumentConventions.DefaultGetCollectionName(type);
    }

    public static String? GetDatabaseName(this Type? type)
    {
        return type is not null ? GetDatabaseAttribute(type)?.Name : null;
    }

    public static TIdentifier? GetIdentifier<TDocument, TIdentifier>(this TDocument document)
    {
        return GetIdentifier<TDocument, TIdentifier>(document, DefaultConventions);
    }

    public static TIdentifier? GetIdentifier<TDocument, TIdentifier>(this TDocument document, DocumentConventions conventions)
    {
        ArgumentNullException.ThrowIfNull(conventions);

        if (document is null)
            return default;

        var property = GetIdentifierProperty(typeof(TDocument), conventions);
        if (property.GetValue(document) is not String id)
            return default;
        if (id is TIdentifier identifier)
            return identifier;

        var prefix = GetDocumentIdPrefix(typeof(TDocument), conventions);
        var text = ! IdentifierConverter.IsText(typeof(TIdentifier)) && id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? id[prefix.Length..] : id;

        return ToIdentifier<TIdentifier>(text);
    }

    public static void SetDocumentId<TDocument, TIdentifier>(this TDocument document, TIdentifier? identifier) where TIdentifier : IEquatable<TIdentifier>
    {
        SetDocumentId(document, identifier, DefaultConventions);
    }

    public static void SetDocumentId<TDocument, TIdentifier>(this TDocument document, TIdentifier? identifier, DocumentConventions conventions) where TIdentifier : IEquatable<TIdentifier>
    {
        ArgumentNullException.ThrowIfNull(conventions);

        if (document is null)
            throw new ArgumentNullException(nameof(document));
        if (identifier is null)
            throw new ArgumentNullException(nameof(identifier));

        var property = GetIdentifierProperty(typeof(TDocument), conventions);

        property.SetValue(document, identifier.ToDocumentId(typeof(TDocument), conventions));
    }

    public static void ThrowIfSessionMismatch(this Type type, IAsyncDocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(session);

        var collection = GetCollectionAttribute(type);
        var database = GetDatabaseAttribute(type);

        if (collection is not null)
            ThrowIfCollectionMismatch(type, collection, session);
        if (database is not null)
            ThrowIfDatabaseMismatch(type, database, session);
    }

    public static String ToDocumentId<TIdentifier>(this TIdentifier? identifier, Type documentType) where TIdentifier : IEquatable<TIdentifier>
    {
        return ToDocumentId(identifier, documentType, DefaultConventions);
    }

    public static String ToDocumentId<TIdentifier>(this TIdentifier? identifier, Type documentType, DocumentConventions conventions) where TIdentifier : IEquatable<TIdentifier>
    {
        ArgumentNullException.ThrowIfNull(documentType);
        ArgumentNullException.ThrowIfNull(conventions);

        if (identifier is null)
            throw new ArgumentNullException(nameof(identifier));

        var text = IdentifierConverter.ToText(identifier);

        return IdentifierConverter.IsText(identifier.GetType()) ? text : GetDocumentIdPrefix(documentType, conventions) + text;
    }

    public static DocumentConventions UseCollectionAttributes(this DocumentConventions conventions)
    {
        ArgumentNullException.ThrowIfNull(conventions);

        var fallback = conventions.FindCollectionName ?? DocumentConventions.DefaultGetCollectionName;

        conventions.FindCollectionName = type => FindCollectionName(type, fallback);

        return conventions;
    }

    internal static String GetDocumentIdPrefix(Type documentType, DocumentConventions conventions)
    {
        var collection = GetCollectionAttribute(documentType)?.Name ?? conventions.GetCollectionName(documentType);

        return conventions.TransformTypeCollectionNameToDocumentIdPrefix(collection) + conventions.IdentityPartsSeparator;
    }

    private static String FindCollectionName(Type type, Func<Type, String> fallback)
    {
        var attribute = GetCollectionAttribute(type);
        if (attribute is not null)
            return attribute.Name;

        return fallback(type);
    }

    private static CollectionAttribute? GetCollectionAttribute(Type type)
    {
        return CollectionAttributeByType.GetOrAdd(type, t => t.GetCustomAttribute<CollectionAttribute>());
    }

    private static DatabaseAttribute? GetDatabaseAttribute(Type type)
    {
        return DatabaseAttributeByType.GetOrAdd(type, t => t.GetCustomAttribute<DatabaseAttribute>());
    }

    private static PropertyInfo GetIdentifierProperty(Type type, DocumentConventions conventions)
    {
        if (conventions.GetIdentityProperty(type) is not PropertyInfo property)
            throw new InvalidOperationException($"Type '{type.Name}' does not have an identifier property. Define a property named 'Id', or the property the document store's {nameof(DocumentConventions.FindIdentityProperty)} convention finds.");
        if (property.PropertyType != typeof(String))
            throw new InvalidOperationException($"Type '{type.Name}' identifier property '{property.Name}' is {property.PropertyType.Name}. RavenDB document ids are strings, so it must be String.");

        return property;
    }

    private static String? GetSessionDatabaseName(IAsyncDocumentSession session)
    {
        return session.Advanced.SessionInfo?.DatabaseName;
    }

    private static void ThrowIfCollectionMismatch(Type type, CollectionAttribute attribute, IAsyncDocumentSession session)
    {
        var collection = session.Advanced.DocumentStore.Conventions.GetCollectionName(type);
        if (String.Equals(collection, attribute.Name, StringComparison.OrdinalIgnoreCase))
            return;

        throw new InvalidOperationException($"Type '{type.Name}' is marked [Collection(\"{attribute.Name}\")], but the document store puts it in the '{collection}' collection. Call {nameof(UseCollectionAttributes)}() on the store's {nameof(DocumentConventions)} before initializing it.");
    }

    private static void ThrowIfDatabaseMismatch(Type type, DatabaseAttribute attribute, IAsyncDocumentSession session)
    {
        var database = GetSessionDatabaseName(session);
        if (database is null)
            throw new InvalidOperationException($"Type '{type.Name}' is marked [Database(\"{attribute.Name}\")], but the session does not report its database through Advanced.SessionInfo, so it cannot be checked.");
        if (String.Equals(database, attribute.Name, StringComparison.OrdinalIgnoreCase))
            return;

        throw new InvalidOperationException($"Type '{type.Name}' is marked [Database(\"{attribute.Name}\")], but the session is open on the '{database}' database. Open the session on '{attribute.Name}', such as with new UnitOfWork(store, \"{attribute.Name}\").");
    }

    private static TIdentifier ToIdentifier<TIdentifier>(String id)
    {
        try
        {
            if (IdentifierConverter.ToIdentifier(id, typeof(TIdentifier)) is TIdentifier identifier)
                return identifier;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or NotSupportedException or OverflowException or TargetInvocationException)
        {
            throw new InvalidOperationException($"Document id '{id}' cannot be converted to {typeof(TIdentifier).Name}.", exception);
        }

        throw new InvalidOperationException($"Document id '{id}' cannot be converted to {typeof(TIdentifier).Name}.");
    }
}
