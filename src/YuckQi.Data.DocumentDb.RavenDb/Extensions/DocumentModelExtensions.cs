using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;
using YuckQi.Data.DocumentDb.RavenDb.Attributes;

namespace YuckQi.Data.DocumentDb.RavenDb.Extensions;

public static class DocumentModelExtensions
{
    private const String DefaultIdPropertyName = "Id";

    private static readonly ConcurrentDictionary<Type, String> CollectionNameByType = new ();
    private static readonly ConcurrentDictionary<Type, String> DatabaseNameByType = new ();
    private static readonly ConcurrentDictionary<Type, PropertyInfo> IdentifierByType = new ();

    public static String? GetCollectionName(this Type? type)
    {
        return type is not null ? CollectionNameByType.GetOrAdd(type, t => GetCollectionAttribute(t)?.Name ?? t.Name) : null;
    }

    public static String? GetDatabaseName(this Type? type)
    {
        return type is not null ? DatabaseNameByType.GetOrAdd(type, t => GetDatabaseAttribute(t).Name) : null;
    }

    public static TIdentifier? GetIdentifier<TDocument, TIdentifier>(this TDocument document)
    {
        if (document is null)
            return default;

        var property = GetIdentifierPropertyInfo(typeof(TDocument)) ?? throw new InvalidOperationException($"{typeof(TDocument).Name} identifier property could not be determined.");
        if (property.GetValue(document) is not String id)
            return default;
        if (id is TIdentifier identifier)
            return identifier;

        return ToIdentifier<TIdentifier>(id);
    }

    public static void SetDocumentId<TDocument, TIdentifier>(this TDocument document, TIdentifier? identifier) where TIdentifier : IEquatable<TIdentifier>
    {
        if (document is null)
            throw new ArgumentNullException(nameof(document));
        if (identifier is null)
            throw new ArgumentNullException(nameof(identifier));

        var property = GetIdentifierPropertyInfo(typeof(TDocument)) ?? throw new InvalidOperationException($"{typeof(TDocument).Name} identifier property could not be determined.");

        property.SetValue(document, identifier.ToDocumentId());
    }

    public static String ToDocumentId<TIdentifier>(this TIdentifier? identifier) where TIdentifier : IEquatable<TIdentifier>
    {
        if (identifier is null)
            throw new ArgumentNullException(nameof(identifier));
        if (identifier is String id)
            return id;

        return TypeDescriptor.GetConverter(typeof(TIdentifier)).ConvertToInvariantString(identifier) ?? throw new InvalidOperationException("Identifier string representation cannot be null.");
    }

    private static CollectionAttribute? GetCollectionAttribute(MemberInfo type)
    {
        return type.GetCustomAttribute(typeof(CollectionAttribute)) as CollectionAttribute;
    }

    private static DatabaseAttribute GetDatabaseAttribute(MemberInfo type)
    {
        if (type.GetCustomAttribute(typeof(DatabaseAttribute)) is DatabaseAttribute attribute)
            return attribute;

        throw new InvalidOperationException($"Type '{type.Name}' is missing the required [{nameof(DatabaseAttribute)}].");
    }

    private static PropertyInfo? GetIdentifierPropertyInfo(Type? type)
    {
        return type is not null ? IdentifierByType.GetOrAdd(type, IdentifierPropertyInfoValueFactory) : null;
    }

    private static PropertyInfo IdentifierPropertyInfoValueFactory(Type type)
    {
        var property = type.GetProperty(DefaultIdPropertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property is null)
            throw new InvalidOperationException($"Type '{type.Name}' does not have an identifier property. Define a property named '{DefaultIdPropertyName}'.");
        if (property.PropertyType != typeof(String))
            throw new InvalidOperationException($"Type '{type.Name}' identifier property '{DefaultIdPropertyName}' is {property.PropertyType.Name}. RavenDB document ids are strings, so it must be String.");

        return property;
    }

    private static TIdentifier ToIdentifier<TIdentifier>(String id)
    {
        var converter = TypeDescriptor.GetConverter(typeof(TIdentifier));

        try
        {
            if (converter.CanConvertFrom(typeof(String)) && converter.ConvertFromInvariantString(id) is TIdentifier identifier)
                return identifier;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or NotSupportedException or OverflowException)
        {
            throw new InvalidOperationException($"Document id '{id}' cannot be converted to {typeof(TIdentifier).Name}.", exception);
        }

        throw new InvalidOperationException($"Document id '{id}' cannot be converted to {typeof(TIdentifier).Name}.");
    }
}
