using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Raven.Client.Documents.Conventions;
using Raven.Client.Documents.Session;
using Raven.Client.Json.Serialization.NewtonsoftJson;
using YuckQi.Data.DocumentDb.RavenDb.Extensions;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.RavenDb.Internal;

internal sealed class DocumentFieldResolver<TDocument>(DocumentConventions conventions)
{
    private const String ArraySuffix = "[]";
    private const String MetadataPrefix = "@metadata";
    private const Char Separator = '.';

    private static readonly String[] CountNames = ["Count", "Length"];

    private readonly IContractResolver? _contracts = (conventions.Serialization as NewtonsoftJsonSerializationConventions)?.JsonContractResolver;

    public DocumentField Resolve(String name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (IsIdentifier(name))
            return new DocumentField(DocumentField.IdentifierName, OrderingType.String, DocumentModelExtensions.GetDocumentIdPrefix(typeof(TDocument), conventions));
        if (name.StartsWith(MetadataPrefix, StringComparison.Ordinal))
            return new DocumentField(name, OrderingType.String);

        var segments = new List<String>();
        var type = (Type?) typeof(TDocument);

        foreach (var segment in name.Split(Separator))
        {
            var isArray = segment.EndsWith(ArraySuffix, StringComparison.Ordinal);
            var memberName = isArray ? segment[..^ArraySuffix.Length] : segment;
            var field = type is null ? (Name: memberName, Type: null) : ResolveMember(type, memberName);
            if (field.Name is null)
                throw new ArgumentException($"'{name}' is not a field of document type '{typeof(TDocument).Name}'. Use the name of a property it stores, or map the entity's property names to the document's with an IPropertyNameResolver.", nameof(name));

            segments.Add(isArray ? $"{field.Name}{ArraySuffix}" : field.Name);
            type = field.Type;
        }

        return new DocumentField(String.Join(Separator, segments), GetOrdering(type));
    }

    private static Boolean AcceptsAnyMember(Type type)
    {
        return type == typeof(Object) || type.IsAbstract || type.GetProperties().Any(t => t.IsDefined(typeof(JsonExtensionDataAttribute)));
    }

    private static JsonProperty? FindProperty(JsonObjectContract contract, String name)
    {
        var properties = contract.Properties.Where(t => ! t.Ignored).ToList();

        return properties.FirstOrDefault(t => t.UnderlyingName == name) ?? properties.FirstOrDefault(t => t.PropertyName == name);
    }

    private OrderingType GetOrdering(Type? type)
    {
        var scalar = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
        if (scalar is { IsEnum: true })
            return conventions.SaveEnumsAsIntegers ? OrderingType.Long : OrderingType.String;

        switch (Type.GetTypeCode(scalar))
        {
            case TypeCode.Byte:
            case TypeCode.Int16:
            case TypeCode.Int32:
            case TypeCode.Int64:
            case TypeCode.SByte:
            case TypeCode.UInt16:
            case TypeCode.UInt32:
            case TypeCode.UInt64:
                return OrderingType.Long;
            case TypeCode.Decimal:
            case TypeCode.Double:
            case TypeCode.Single:
                return OrderingType.Double;
            default:
                return OrderingType.String;
        }
    }

    private Boolean IsIdentifier(String name)
    {
        if (name == DocumentField.IdentifierName)
            return true;

        var identity = conventions.GetIdentityProperty(typeof(TDocument));
        if (identity is null)
            return false;
        if (identity.Name == name)
            return true;

        return name == nameof(IDomainEntity<Int32>.Identifier) && typeof(TDocument).GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is null;
    }

    private (String? Name, Type? Type) ResolveMember(Type type, String name)
    {
        var contract = _contracts?.ResolveContract(Nullable.GetUnderlyingType(type) ?? type);

        while (contract is JsonArrayContract array)
        {
            if (CountNames.Contains(name))
                return (name, typeof(Int32));

            contract = array.CollectionItemType is null ? null : _contracts?.ResolveContract(array.CollectionItemType);
        }

        if (contract is not JsonObjectContract { Converter: null } document)
            return (name, null);

        var property = FindProperty(document, name);
        if (property is not null)
            return (property.PropertyName ?? name, property.Converter is null ? property.PropertyType : null);
        if (AcceptsAnyMember(document.UnderlyingType))
            return (name, null);

        return (null, null);
    }
}
