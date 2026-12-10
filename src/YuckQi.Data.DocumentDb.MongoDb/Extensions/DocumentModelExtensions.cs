using System.Collections.Concurrent;
using System.Reflection;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Attributes;

namespace YuckQi.Data.DocumentDb.MongoDb.Extensions;

public static class DocumentModelExtensions
{
    private static readonly ConcurrentDictionary<Type, String> CollectionNameByType = new ();
    private static readonly ConcurrentDictionary<Type, String> DatabaseNameByType = new ();
    private static readonly ConcurrentDictionary<Type, BsonMemberMap> IdentifierByType = new ();

    public static String? GetCollectionName(this Type? type)
    {
        return type is not null ? CollectionNameByType.GetOrAdd(type, CollectionNameValueFactory) : null;
    }

    public static String? GetDatabaseName(this Type? type)
    {
        return type is not null ? DatabaseNameByType.GetOrAdd(type, t => GetDatabaseAttribute(t).Name) : null;
    }

    public static TIdentifier? GetIdentifier<TDocument, TIdentifier>(this TDocument document)
    {
        if (document is null)
            return default;

        var member = GetIdentifierMemberMap(typeof(TDocument));
        var value = member.Getter(document);
        if (value is null)
            return default;
        if (value is TIdentifier identifier)
            return identifier;

        throw GetIdentifierMismatchException(typeof(TDocument), member.MemberType, typeof(TIdentifier));
    }

    public static StringFieldDefinition<TDocument, TIdentifier?>? GetIdentifierFieldDefinition<TDocument, TIdentifier>(this Type? type)
    {
        if (type is null)
            return null;

        if (type != typeof(TDocument))
            throw new ArgumentException($"Type of '{type.FullName}' must match '{typeof(TDocument).Name}'.");

        type.ThrowIfIdentifierMismatch<TIdentifier>();

        var member = GetIdentifierMemberMap(typeof(TDocument));
        var field = new StringFieldDefinition<TDocument, TIdentifier?>(member.MemberName);

        return field;
    }

    internal static Boolean OmitsIdentifier<TDocument>(this TDocument document)
    {
        if (document is null)
            return false;

        var member = GetIdentifierMemberMap(typeof(TDocument));

        return member.IdGenerator is null && ! member.ShouldSerialize(document, member.Getter(document));
    }

    internal static void ThrowIfIdentifierMismatch<TIdentifier>(this Type type)
    {
        var member = GetIdentifierMemberMap(type);
        var memberType = Nullable.GetUnderlyingType(member.MemberType) ?? member.MemberType;
        if (memberType.IsAssignableFrom(typeof(TIdentifier)) || typeof(TIdentifier).IsAssignableFrom(memberType))
            return;

        throw GetIdentifierMismatchException(type, member.MemberType, typeof(TIdentifier));
    }

    private static String CollectionNameValueFactory(Type type)
    {
        var name = GetCollectionAttribute(type)?.Name;
        if (name is not null)
            return name;

        if (type.IsGenericType)
            throw new InvalidOperationException($"The collection of generic type '{type}' is unknown, because its name is the same for every type argument. Apply [{nameof(CollectionAttribute)}] to it, or use a type that derives from it.");

        return type.Name;
    }

    private static CollectionAttribute? GetCollectionAttribute(MemberInfo type)
    {
        return type.GetCustomAttribute(typeof(CollectionAttribute)) as CollectionAttribute;
    }

    private static DatabaseAttribute GetDatabaseAttribute(MemberInfo type)
    {
        if (type.GetCustomAttribute(typeof(DatabaseAttribute)) is DatabaseAttribute attribute)
            return attribute;

        throw new InvalidOperationException($"The database of type '{type.Name}' is unknown. Apply [{nameof(DatabaseAttribute)}] to it, or pass a database name to the handler.");
    }

    private static BsonMemberMap GetIdentifierMemberMap(Type type)
    {
        return IdentifierByType.GetOrAdd(type, IdentifierMemberMapValueFactory);
    }

    private static InvalidOperationException GetIdentifierMismatchException(Type type, Type memberType, Type identifierType)
    {
        return new InvalidOperationException($"{type.Name} identifier type {memberType.Name} does not match declared type {identifierType.Name}.");
    }

    private static BsonMemberMap IdentifierMemberMapValueFactory(Type type)
    {
        var member = BsonClassMap.LookupClassMap(type).IdMemberMap;
        if (member is not null)
            return member;

        throw new InvalidOperationException($"Type '{type.Name}' does not have an identifier member. Apply [{nameof(BsonIdAttribute)}], name a property 'Id', 'id' or '_id', or map one with {nameof(BsonClassMap)}.{nameof(BsonClassMap.MapIdMember)}.");
    }
}
