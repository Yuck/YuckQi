using System.Globalization;
using System.Reflection;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;

namespace YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;

internal sealed class TableWrite<TDocument>
{
    private const String ConditionalCheckFailed = "ConditionalCheckFailed";
    private const String KeyExists = $"attribute_exists({KeyName})";
    private const String KeyName = "#key";
    private const String KeyNotExists = $"attribute_not_exists({KeyName})";
    private const Int32 TransactionLimit = 100;
    private const String VersionEquals = $"{VersionName} = {VersionValue}";
    private const String VersionName = "#version";
    private const String VersionNotExists = $"attribute_not_exists({VersionName})";
    private const String VersionValue = ":version";

    private readonly IDynamoDBContext _context;
    private readonly String _hashKey;
    private readonly String? _rangeKey;
    private readonly ITable _table;
    private readonly String? _versionAttribute;
    private readonly PropertyInfo? _versionProperty;
    private readonly Type? _versionType;

    public TableWrite(IDynamoDBContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var table = context.GetTargetTable<TDocument>();
        var hashKeys = table.HashKeys ?? [];
        if (hashKeys.Count == 0)
            throw new InvalidOperationException($"The table of {typeof(TDocument).Name} has no hash key.");

        _context = context;
        _hashKey = hashKeys[0];
        _rangeKey = table.RangeKeys?.FirstOrDefault();
        _table = table;
        _versionProperty = typeof(TDocument).GetProperties(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(t => t.GetCustomAttribute<DynamoDBVersionAttribute>(true) is not null);
        _versionAttribute = GetVersionAttributeName(_versionProperty);
        _versionType = GetVersionType(_versionProperty);
    }

    public Task<Int32?> Create(IReadOnlyList<TDocument> documents, CancellationToken cancellationToken)
    {
        return Write(documents, PrepareCreation, cancellationToken);
    }

    public Task<Boolean> Create(TDocument document, CancellationToken cancellationToken)
    {
        return Put(document, PrepareCreation, cancellationToken);
    }

    public async Task<Boolean> Delete(TDocument document, CancellationToken cancellationToken)
    {
        var item = _context.ToDocument(document);
        var version = ReadVersion(item);
        var condition = version is null ? ToCondition(KeyExists) : ToCondition($"{KeyExists} AND {VersionEquals}", version);
        var config = new DeleteItemOperationConfig { ConditionalExpression = condition };

        try
        {
            await _table.DeleteItemAsync(item, config, cancellationToken);
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }

        return true;
    }

    public Int32? FindRepeatedKey(IReadOnlyList<TDocument> documents)
    {
        var keys = new HashSet<(Primitive? Hash, Primitive? Range)>();

        for (var i = 0; i < documents.Count; i++)
        {
            var item = _context.ToDocument(documents[i]);
            if (! keys.Add((ReadPrimitive(item, _hashKey), ReadPrimitive(item, _rangeKey))))
                return i;
        }

        return null;
    }

    public Task<Int32?> Revise(IReadOnlyList<TDocument> documents, CancellationToken cancellationToken)
    {
        return Write(documents, PrepareRevision, cancellationToken);
    }

    public Task<Boolean> Revise(TDocument document, CancellationToken cancellationToken)
    {
        return Put(document, PrepareRevision, cancellationToken);
    }

    private void AssignVersion(TDocument document, Object? version)
    {
        if (document is null || version is null)
            return;

        _versionProperty?.SetValue(document, version);
    }

    private static async Task<Int32?> Execute(IDocumentTransactWrite transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.ExecuteAsync(cancellationToken);
        }
        catch (TransactionCanceledException exception)
        {
            var reasons = exception.CancellationReasons ?? [];
            var index = reasons.FindIndex(t => t.Code == ConditionalCheckFailed);
            if (index < 0)
                throw;

            return index;
        }

        return null;
    }

    private static String? GetVersionAttributeName(PropertyInfo? property)
    {
        if (property is null)
            return null;

        var attributeName = property.GetCustomAttribute<DynamoDBVersionAttribute>(true)?.AttributeName;

        return String.IsNullOrEmpty(attributeName) ? property.Name : attributeName;
    }

    private static Type? GetVersionType(PropertyInfo? property)
    {
        if (property is null)
            return null;

        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (! property.CanWrite || ! IsNumeric(type))
            throw new InvalidOperationException($"{typeof(TDocument).Name} version property '{property.Name}' must be a writable numeric property.");

        return type;
    }

    private static Boolean IsNumeric(Type type)
    {
        return Type.GetTypeCode(type) is TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Decimal;
    }

    private (Expression Condition, Object? Version) PrepareCreation(Document item)
    {
        if (_versionAttribute is null)
            return (ToCondition(KeyNotExists), null);

        var current = ReadVersion(item);
        var version = SetVersion(item, current?.AsDecimal() ?? 0);

        return (ToCondition(KeyNotExists), version);
    }

    private (Expression Condition, Object? Version) PrepareRevision(Document item)
    {
        if (_versionAttribute is null)
            return (ToCondition(KeyExists), null);

        var current = ReadVersion(item);
        var version = SetVersion(item, current is null ? 0 : current.AsDecimal() + 1);
        if (current is null)
            return (ToCondition($"{KeyExists} AND {VersionNotExists}"), version);

        return (ToCondition($"{KeyExists} AND {VersionEquals}", current), version);
    }

    private async Task<Boolean> Put(TDocument document, Func<Document, (Expression Condition, Object? Version)> prepare, CancellationToken cancellationToken)
    {
        var item = _context.ToDocument(document);
        var (condition, version) = prepare(item);
        var config = new PutItemOperationConfig { ConditionalExpression = condition };

        try
        {
            await _table.PutItemAsync(item, config, cancellationToken);
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }

        AssignVersion(document, version);

        return true;
    }

    private static Primitive? ReadPrimitive(Document item, String? attributeName)
    {
        if (attributeName is null || ! item.TryGetValue(attributeName, out var entry))
            return null;

        return entry as Primitive;
    }

    private Primitive? ReadVersion(Document item)
    {
        return ReadPrimitive(item, _versionAttribute);
    }

    private Object? SetVersion(Document item, Decimal version)
    {
        if (_versionAttribute is null || _versionType is null)
            return null;

        var value = Convert.ChangeType(version, _versionType, CultureInfo.InvariantCulture);

        item[_versionAttribute] = new Primitive(version.ToString(CultureInfo.InvariantCulture), true);

        return value;
    }

    private Expression ToCondition(String statement, Primitive? version = null)
    {
        var expression = new Expression { ExpressionStatement = statement };

        expression.ExpressionAttributeNames[KeyName] = _hashKey;

        if (_versionAttribute is not null && statement.Contains(VersionName, StringComparison.Ordinal))
            expression.ExpressionAttributeNames[VersionName] = _versionAttribute;
        if (version is not null)
            expression.ExpressionAttributeValues[VersionValue] = version;

        return expression;
    }

    private async Task<Int32?> Write(IReadOnlyList<TDocument> documents, Func<Document, (Expression Condition, Object? Version)> prepare, CancellationToken cancellationToken)
    {
        var offset = 0;

        foreach (var group in documents.Chunk(TransactionLimit))
        {
            var transaction = _table.CreateTransactWrite();
            var versions = new List<Object?>();

            foreach (var document in group)
            {
                var item = _context.ToDocument(document);
                var (condition, version) = prepare(item);

                transaction.AddDocumentToPut(item, new TransactWriteItemOperationConfig { ConditionalExpression = condition });
                versions.Add(version);
            }

            var failed = await Execute(transaction, cancellationToken);
            if (failed is not null)
                return offset + failed;

            for (var i = 0; i < group.Length; i++)
                AssignVersion(group[i], versions[i]);

            offset += group.Length;
        }

        return null;
    }
}
