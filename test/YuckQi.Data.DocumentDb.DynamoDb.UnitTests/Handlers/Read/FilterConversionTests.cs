using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Extensions;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read.Options;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Write;
using YuckQi.Data.Filtering;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Handlers.Read;

public class FilterConversionTests
{
    private static readonly DateTime Moment = new (2026, 1, 1, 10, 0, 1, 500, DateTimeKind.Utc);

    private static readonly TestCaseData[] StoredValues =
    [
        new TestCaseData(nameof(Parcel.Color), ParcelColor.Red),
        new TestCaseData(nameof(Parcel.Color), 1),
        new TestCaseData(nameof(Parcel.Color), "Red"),
        new TestCaseData(nameof(Parcel.CreationMoment), new DateTimeOffset(Moment)),
        new TestCaseData(nameof(Parcel.CreationMoment), new DateTimeOffset(Moment).ToOffset(TimeSpan.FromHours(2))),
        new TestCaseData(nameof(Parcel.CreationMoment), Moment),
        new TestCaseData(nameof(Parcel.Expires), Moment.AddYears(20)),
        new TestCaseData(nameof(Parcel.Expires), new DateTimeOffset(Moment.AddYears(20))),
        new TestCaseData(nameof(Parcel.ShippedAt), new DateTimeOffset(Moment)),
        new TestCaseData(nameof(Parcel.Stamp), Moment)
    ];

    [TestCaseSource(nameof(StoredValues))]
    public async Task GetList_SendsValueAsStored(String field, Object value)
    {
        var requests = new Requests();
        var parcel = CreateParcel();

        await new CreationHandler<Parcel, Int32, IDynamoDBContext>().Create(parcel, requests.Context, CancellationToken.None);
        await new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t).GetList([new FilterCriteria(field, value)], requests.Context, CancellationToken.None);

        var sent = requests.Scans.Single().ExpressionAttributeValues[":f0"];
        var stored = requests.Puts.Single().Item[field];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sent.S, Is.EqualTo(stored.S));
            Assert.That(sent.N, Is.EqualTo(stored.N));
        }
    }

    [Test]
    public async Task Get_WithDateTimeOffsetConverter_ReadsMomentsBack()
    {
        var requests = new Requests();
        var handler = new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t);

        await new CreationHandler<Parcel, Int32, IDynamoDBContext>().Create(CreateParcel(), requests.Context, CancellationToken.None);

        requests.Item = requests.Puts.Single().Item;

        var parcel = await handler.Get(1, requests.Context, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parcel?.CreationMoment, Is.EqualTo(new DateTimeOffset(Moment)));
            Assert.That(parcel?.ShippedAt, Is.EqualTo(new DateTimeOffset(Moment)));
            Assert.That(parcel?.ReturnedAt, Is.Null);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Reads_UseConsistentReadOption(Boolean consistentRead)
    {
        var requests = new Requests();
        var options = new ReadOptions(consistentRead);
        var retrieval = new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t, options: options);
        var search = new SearchHandler<Parcel, Int32, IDynamoDBContext>(options: options);

        await retrieval.Get(1, requests.Context, CancellationToken.None);
        await retrieval.GetList([new FilterCriteria(nameof(Parcel.Identifier), 1)], requests.Context, CancellationToken.None);
        await search.Search(Array.Empty<FilterCriteria>(), new Page(1, 10), [], requests.Context, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requests.Gets.Single().ConsistentRead ?? false, Is.EqualTo(consistentRead));
            Assert.That(requests.Queries.Single().ConsistentRead ?? false, Is.EqualTo(consistentRead));
            Assert.That(requests.Scans.Single().ConsistentRead ?? false, Is.EqualTo(consistentRead));
        }
    }

    [TestCase("Labels.Color", "Labels.Color")]
    [TestCase("Notes", "nt")]
    [TestCase("nt", "nt")]
    [TestCase("Size.Width", "Size.Width")]
    public async Task GetList_WithKnownField_NamesStoredAttribute(String field, String expected)
    {
        var requests = new Requests();

        await new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t).GetList([new FilterCriteria(field, "x")], requests.Context, CancellationToken.None);

        Assert.That(String.Join('.', requests.Scans.Single().ExpressionAttributeNames.Values), Is.EqualTo(expected));
    }

    [TestCase("Nmae")]
    [TestCase("Size.Wdith")]
    [TestCase("Hidden")]
    [TestCase("")]
    public async Task GetList_WithUnknownField_ThrowsArgumentException(String field)
    {
        var requests = new Requests();
        var handler = new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t);

        await Assert.ThrowsAsync<ArgumentException>(() => handler.GetList([new FilterCriteria(field, "x")], requests.Context, CancellationToken.None));
    }

    [Test]
    public async Task GetList_WithUnknownFieldAndUnmappedFieldsAllowed_UsesNameAsGiven()
    {
        var requests = new Requests();
        var handler = new RetrievalHandler<Parcel, Int32, IDynamoDBContext>(t => t, options: new ReadOptions(allowUnmappedFields: true));

        await handler.GetList([new FilterCriteria("ttl", 5)], requests.Context, CancellationToken.None);

        Assert.That(requests.Scans.Single().ExpressionAttributeNames["#f0_0"], Is.EqualTo("ttl"));
    }

    [Test]
    public async Task GetList_WithCasedTable_AcceptsNameIgnoringCase()
    {
        var requests = new Requests();

        await new RetrievalHandler<CasedParcel, Int32, IDynamoDBContext>(t => t).GetList([new FilterCriteria("name", "x")], requests.Context, CancellationToken.None);

        Assert.That(requests.Scans.Single().ExpressionAttributeNames["#f0_0"], Is.EqualTo("name"));
    }

    private static Parcel CreateParcel()
    {
        return new Parcel
        {
            Color = ParcelColor.Red,
            CreationMoment = new DateTimeOffset(Moment).ToOffset(TimeSpan.FromHours(-5)),
            Expires = Moment.AddYears(20),
            Identifier = 1,
            ShippedAt = new DateTimeOffset(Moment),
            Stamp = Moment
        };
    }

    private sealed class Requests
    {
        public DynamoDBContext Context { get; }

        public List<GetItemRequest> Gets { get; } = [];

        public Dictionary<String, AttributeValue>? Item { get; set; }

        public List<PutItemRequest> Puts { get; } = [];

        public List<QueryRequest> Queries { get; } = [];

        public List<ScanRequest> Scans { get; } = [];

        public Requests()
        {
            var client = new Mock<IAmazonDynamoDB>();

            client.Setup(t => t.GetItemAsync(It.IsAny<GetItemRequest>(), It.IsAny<CancellationToken>())).Callback((GetItemRequest request, CancellationToken _) => Gets.Add(request)).ReturnsAsync(() => new GetItemResponse { Item = Item });
            client.Setup(t => t.PutItemAsync(It.IsAny<PutItemRequest>(), It.IsAny<CancellationToken>())).Callback((PutItemRequest request, CancellationToken _) => Puts.Add(request)).ReturnsAsync(new PutItemResponse());
            client.Setup(t => t.QueryAsync(It.IsAny<QueryRequest>(), It.IsAny<CancellationToken>())).Callback((QueryRequest request, CancellationToken _) => Queries.Add(request)).ReturnsAsync(new QueryResponse { Items = [] });
            client.Setup(t => t.ScanAsync(It.IsAny<ScanRequest>(), It.IsAny<CancellationToken>())).Callback((ScanRequest request, CancellationToken _) => Scans.Add(request)).ReturnsAsync(new ScanResponse { Items = [] });

            Context = new DynamoDBContextBuilder().WithDynamoDBClient(() => client.Object).AddDateTimeOffsetConverter().ConfigureContext(t => t.DisableFetchingTableMetadata = true).Build();
        }
    }

    [DynamoDBTable("CasedParcels", AttributeCasing = CaseMode.CamelCase)]
    public class CasedParcel : IDomainEntity<Int32>
    {
        [DynamoDBHashKey] public Int32 Identifier { get; set; }

        public String? Name { get; set; }
    }

    public sealed class ColorConverter : IPropertyConverter
    {
        public Object FromEntry(DynamoDBEntry entry)
        {
            return Enum.Parse<ParcelColor>(entry.AsString());
        }

        public DynamoDBEntry ToEntry(Object value)
        {
            return new Primitive(value.ToString());
        }
    }

    [DynamoDBTable("Parcels")]
    public class Parcel : IDomainEntity<Int32>, ICreationMoment
    {
        [DynamoDBProperty(typeof(ColorConverter))] public ParcelColor Color { get; set; }

        public DateTimeOffset CreationMoment { get; set; }

        [DynamoDBProperty(StoreAsEpochLong = true)] public DateTime Expires { get; set; }

        [DynamoDBIgnore] public String? Hidden { get; set; }

        [DynamoDBHashKey] public Int32 Identifier { get; set; }

        public Dictionary<String, String>? Labels { get; set; }

        [DynamoDBProperty("nt")] public String? Notes { get; set; }

        public DateTimeOffset? ReturnedAt { get; set; }

        public DateTimeOffset? ShippedAt { get; set; }

        public ParcelSize? Size { get; set; }

        public DateTime Stamp { get; set; }
    }

    public enum ParcelColor
    {
        None,
        Red
    }

    public class ParcelSize
    {
        public Int32 Width { get; set; }
    }
}
