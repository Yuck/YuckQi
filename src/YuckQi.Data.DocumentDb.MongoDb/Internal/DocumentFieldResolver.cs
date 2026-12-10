using MongoDB.Bson.Serialization;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.Internal;

internal sealed class DocumentFieldResolver<TDocument>
{
    private const Char PositionalPrefix = '$';
    private const Char Separator = '.';

    public DocumentField Resolve(String name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var elements = new List<String>();
        var members = new List<String>();
        var serializer = (IBsonSerializer?) BsonSerializer.LookupSerializer<TDocument>();

        foreach (var segment in name.Split(Separator))
        {
            var field = ResolveSegment(serializer, segment);
            if (field is null)
                throw new ArgumentException($"'{name}' is not a field of document type '{typeof(TDocument).Name}'. Use the name of a property it maps, or map the entity's property names to the document's with an IPropertyNameResolver.", nameof(name));

            elements.Add(field.ElementName);
            members.Add(field.MemberName);
            serializer = field.Serializer;
        }

        return new DocumentField(String.Join(Separator, elements), String.Join(Separator, members), serializer);
    }

    private static DocumentFieldSegment? FindDerivedMember(Type type, String name)
    {
        var types = BsonClassMap.GetRegisteredClassMaps().Select(t => t.ClassType).Where(t => t != type && ! t.ContainsGenericParameters && type.IsAssignableFrom(t)).ToArray();
        var member = types.SelectMany(t => BsonClassMap.LookupClassMap(t).AllMemberMaps).FirstOrDefault(t => t.MemberName == name || t.ElementName == name);
        if (member is null)
            return null;

        return new DocumentFieldSegment(member.ElementName, member.ElementName, member.GetSerializer());
    }

    private static DocumentFieldSegment? FindMember(Type type, String name)
    {
        if (! BsonClassMap.IsClassMapRegistered(type))
            return null;

        var map = BsonClassMap.LookupClassMap(type);
        var member = map.AllMemberMaps.FirstOrDefault(t => t.ElementName == name);
        if (member is null && name == nameof(IDomainEntity<Int32>.Identifier))
            member = map.IdMemberMap;
        if (member is not null)
            return new DocumentFieldSegment(member.ElementName, member.MemberName, member.GetSerializer());

        var isDiscriminator = BsonSerializer.LookupDiscriminatorConvention(type).ElementName == name;
        if (isDiscriminator || map.ExtraElementsMemberMap is not null)
            return new DocumentFieldSegment(name, name, null);

        return null;
    }

    private static Boolean IsPosition(String segment)
    {
        return segment.StartsWith(PositionalPrefix) || segment.Length > 0 && segment.All(Char.IsAsciiDigit);
    }

    private static DocumentFieldSegment? ResolveSegment(IBsonSerializer? serializer, String segment)
    {
        var current = serializer;

        while (current is IBsonArraySerializer array and not IBsonDictionarySerializer && array.TryGetItemSerializationInfo(out var item))
        {
            if (IsPosition(segment))
                return new DocumentFieldSegment(segment, segment, item.Serializer);

            current = item.Serializer;
        }

        if (current is not IBsonDocumentSerializer document || current is IBsonDictionarySerializer)
            return new DocumentFieldSegment(segment, segment, null);

        if (document.TryGetMemberSerializationInfo(segment, out var member))
            return new DocumentFieldSegment(member.ElementName ?? segment, segment, member.Serializer);

        return FindMember(current.ValueType, segment) ?? FindDerivedMember(current.ValueType, segment);
    }
}
