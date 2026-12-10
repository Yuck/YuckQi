using MongoDB.Bson.Serialization;

namespace YuckQi.Data.DocumentDb.MongoDb.Internal;

internal sealed record DocumentFieldSegment(String ElementName, String MemberName, IBsonSerializer? Serializer);
