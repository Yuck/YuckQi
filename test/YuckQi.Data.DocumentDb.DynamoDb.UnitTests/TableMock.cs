using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using Moq;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests;

public sealed class TableMock
{
    private const String PageKey = "page";

    private readonly List<Document>[] _pages;

    public Mock<IAmazonDynamoDB> Client { get; } = new();

    public List<DeleteItemRequest> DeleteItems { get; } = [];

    public List<GetItemRequest> GetItems { get; } = [];

    public List<PutItemRequest> PutItems { get; } = [];

    public List<QueryRequest> Queries { get; } = [];

    public List<ScanRequest> Scans { get; } = [];

    public ITable Table { get; }

    public List<CancellationToken> Tokens { get; } = [];

    public List<TransactWriteItemsRequest> TransactWrites { get; } = [];

    public Func<Int32, Exception?> WriteFailure { get; set; } = _ => null;

    public TableMock(String hashKey, String? rangeKey, params List<Document>[] pages)
    {
        _pages = pages;

        var builder = new TableBuilder(Client.Object, "SurLaTable").AddHashKey(hashKey, DynamoDBEntryType.Numeric);
        if (rangeKey is not null)
            builder = builder.AddRangeKey(rangeKey, DynamoDBEntryType.String);

        Table = builder.Build();

        Client.Setup(t => t.QueryAsync(It.IsAny<QueryRequest>(), It.IsAny<CancellationToken>())).Returns((QueryRequest request, CancellationToken cancellationToken) =>
        {
            Queries.Add(request);
            Tokens.Add(cancellationToken);

            var page = GetPageIndex(request.ExclusiveStartKey);

            return Task.FromResult(new QueryResponse { Items = GetItemsOf(page), LastEvaluatedKey = GetNextKey(page) });
        });
        Client.Setup(t => t.ScanAsync(It.IsAny<ScanRequest>(), It.IsAny<CancellationToken>())).Returns((ScanRequest request, CancellationToken cancellationToken) =>
        {
            Scans.Add(request);
            Tokens.Add(cancellationToken);

            var page = GetPageIndex(request.ExclusiveStartKey);

            return Task.FromResult(new ScanResponse { Items = GetItemsOf(page), LastEvaluatedKey = GetNextKey(page) });
        });
        Client.Setup(t => t.PutItemAsync(It.IsAny<PutItemRequest>(), It.IsAny<CancellationToken>())).Returns((PutItemRequest request, CancellationToken cancellationToken) =>
        {
            PutItems.Add(request);
            Tokens.Add(cancellationToken);

            return Complete(PutItems.Count, new PutItemResponse());
        });
        Client.Setup(t => t.DeleteItemAsync(It.IsAny<DeleteItemRequest>(), It.IsAny<CancellationToken>())).Returns((DeleteItemRequest request, CancellationToken cancellationToken) =>
        {
            DeleteItems.Add(request);
            Tokens.Add(cancellationToken);

            return Complete(DeleteItems.Count, new DeleteItemResponse());
        });
        Client.Setup(t => t.TransactWriteItemsAsync(It.IsAny<TransactWriteItemsRequest>(), It.IsAny<CancellationToken>())).Returns((TransactWriteItemsRequest request, CancellationToken cancellationToken) =>
        {
            TransactWrites.Add(request);
            Tokens.Add(cancellationToken);

            return Complete(TransactWrites.Count, new TransactWriteItemsResponse());
        });
    }

    public Mock<IDynamoDBContext> CreateScope<TDocument>(Func<Document, TDocument> map)
    {
        var scope = new Mock<IDynamoDBContext>();

        scope.Setup(t => t.GetTargetTable<TDocument>()).Returns(Table);
        scope.Setup(t => t.FromDocument<TDocument>(It.IsAny<Document>())).Returns(map);
        scope.Setup(t => t.FromDocuments<TDocument>(It.IsAny<IEnumerable<Document>>())).Returns((IEnumerable<Document> documents) => documents.Select(map));

        return scope;
    }

    public Mock<IDynamoDBContext> CreateWriteScope<TDocument>(Func<TDocument, Document> map)
    {
        var scope = new Mock<IDynamoDBContext>();

        scope.Setup(t => t.GetTargetTable<TDocument>()).Returns(Table);
        scope.Setup(t => t.ToDocument(It.IsAny<TDocument>())).Returns(map);

        return scope;
    }

    public void SetItem(Document? document)
    {
        Client.Setup(t => t.GetItemAsync(It.IsAny<GetItemRequest>(), It.IsAny<CancellationToken>())).Returns((GetItemRequest request, CancellationToken _) =>
        {
            GetItems.Add(request);

            return Task.FromResult(new GetItemResponse { Item = document?.ToAttributeMap(DynamoDBEntryConversion.V2) });
        });
    }

    private Task<TResponse> Complete<TResponse>(Int32 call, TResponse response)
    {
        var failure = WriteFailure(call);

        return failure is null ? Task.FromResult(response) : Task.FromException<TResponse>(failure);
    }

    private List<Dictionary<String, AttributeValue>> GetItemsOf(Int32 page)
    {
        if (page >= _pages.Length)
            return [];

        return _pages[page].Select(t => t.ToAttributeMap(DynamoDBEntryConversion.V2)).ToList();
    }

    private Dictionary<String, AttributeValue>? GetNextKey(Int32 page)
    {
        if (page + 1 >= _pages.Length)
            return null;

        return new Dictionary<String, AttributeValue> { [PageKey] = new() { N = (page + 1).ToString(CultureInfo.InvariantCulture) } };
    }

    private static Int32 GetPageIndex(Dictionary<String, AttributeValue>? exclusiveStartKey)
    {
        if (exclusiveStartKey is null || ! exclusiveStartKey.TryGetValue(PageKey, out var value))
            return 0;

        return Int32.Parse(value.N, CultureInfo.InvariantCulture);
    }
}
