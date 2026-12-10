using System.Reflection;

namespace YuckQi.Data.DocumentDb.DynamoDb.Internal;

internal sealed record AttributePath(IReadOnlyList<String> Names, PropertyInfo? Property);
