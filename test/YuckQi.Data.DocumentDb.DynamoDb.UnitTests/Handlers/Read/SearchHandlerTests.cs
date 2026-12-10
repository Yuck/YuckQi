using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Handlers.Read;

public class SearchHandlerTests
{
    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);
    }

    [Test]
    public void Search_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var page = new Page(1, 10);
        var sort = new[] { new SortCriteria("Name", SortOrder.Ascending) };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Search(parameters, page, sort, null);
    }

    [Test]
    public async Task Search_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Name", "ABC") };
        var page = new Page(1, 10);
        var sort = new[] { new SortCriteria("Name", SortOrder.Ascending) };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Search(parameters, page, sort, null, CancellationToken.None);
    }

    [Test]
    public void Search_WithObjectParameters_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new { Name = "ABC" };
        var page = new Page(1, 10);
        var sort = new[] { new SortCriteria("Name", SortOrder.Ascending) };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Search(parameters, page, sort, null);
    }

    [Test]
    public async Task Search_Async_WithObjectParameters_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new { Name = "ABC" };
        var page = new Page(1, 10);
        var sort = new[] { new SortCriteria("Name", SortOrder.Ascending) };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Search(parameters, page, sort, null, CancellationToken.None);
    }

    [Test]
    public async Task Search_Async_SortsAndPagesInMemory_AndCountsEveryMatch()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(3, "C"), CreateDocument(1, "A")], [CreateDocument(5, "E"), CreateDocument(2, "B"), CreateDocument(4, "D")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, "Z") };
        var page = new Page(2, 2);
        var sort = new[] { new SortCriteria("Name", SortOrder.Ascending) };

        var result = await handler.Search(parameters, page, sort, scope.Object, CancellationToken.None);

        Assert.That(result.Items.Select(t => t.Name), Is.EqualTo(new[] { "C", "D" }));
        Assert.That(result.TotalCount, Is.EqualTo(5));
        Assert.That(result.PageNumber, Is.EqualTo(2));
        Assert.That(result.PageSize, Is.EqualTo(2));
    }

    [Test]
    public async Task Search_Async_ReusesPageReadForTotal()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")], [CreateDocument(2, "B")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, "Z") };
        var page = new Page(1, 1);

        var result = await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(result.TotalCount, Is.EqualTo(2));
        Assert.That(table.Scans, Has.Count.EqualTo(2));
        Assert.That(table.Scans.Select(t => t.Select), Is.All.EqualTo(Select.ALL_ATTRIBUTES));
    }

    [Test]
    public void Search_SortsDescendingAndPagesInMemory()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A"), CreateDocument(2, "B"), CreateDocument(3, "C")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var page = new Page(1, 2);
        var sort = new[] { new SortCriteria("Name", SortOrder.Descending) };

        var result = handler.Search(Array.Empty<FilterCriteria>(), page, sort, scope.Object);

        Assert.That(result.Items.Select(t => t.Name), Is.EqualTo(new[] { "C", "B" }));
        Assert.That(result.TotalCount, Is.EqualTo(3));
        Assert.That(table.Scans, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Search_Async_WithHashKeyEquality_QueriesOnce()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Identifier", 1) };
        var page = new Page(1, 10);

        var result = await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(result.TotalCount, Is.EqualTo(1));
        Assert.That(table.Scans, Is.Empty);
        Assert.That(table.Queries.Single().KeyConditionExpression, Is.EqualTo("#k0_0 = :k0"));
    }

    [Test]
    public async Task Search_Async_WithEmptyInFilter_ReturnsEmptyPageWithoutReading()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.In, Array.Empty<Int32>()) };
        var page = new Page(1, 10);

        var result = await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(result.Items, Is.Empty);
        Assert.That(result.TotalCount, Is.Zero);
        Assert.That(table.Scans, Is.Empty);
    }

    [Test]
    public async Task Search_Async_WithBooleanValue_ConvertsLikeDefaultContext()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>();
        var parameters = new[] { new FilterCriteria("IsActive", false) };
        var page = new Page(1, 10);

        await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().ExpressionAttributeValues[":f0"].N, Is.EqualTo("0"));
    }

    [Test]
    public async Task Search_Async_WithV2Conversion_SendsBool()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>(DynamoDBEntryConversion.V2);
        var parameters = new[] { new FilterCriteria("IsActive", false) };
        var page = new Page(1, 10);

        await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().ExpressionAttributeValues[":f0"].BOOL, Is.False);
    }

    [Test]
    public async Task Search_Async_WithMapperAndV2Conversion_SendsBool()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(null, DynamoDBEntryConversion.V2);
        var parameters = new[] { new FilterCriteria("IsActive", true) };
        var page = new Page(1, 10);

        await handler.Search(parameters, page, [], scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().ExpressionAttributeValues[":f0"].BOOL, Is.True);
    }

    [Test]
    public async Task Count_Async_WithFilter_ScansKeysOnlyAndKeepsFilter()
    {
        var table = new TableMock("Identifier", "Name", [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new CountingSearchHandler();
        var parameters = new[] { new FilterCriteria("Score", 5) };

        var count = await handler.Count(parameters, scope.Object, CancellationToken.None);
        var scan = table.Scans.Single();

        Assert.That(count, Is.EqualTo(1));
        Assert.That(scan.FilterExpression, Is.EqualTo("#f0_0 = :f0"));
        Assert.That(scan.ExpressionAttributeNames["#f0_0"], Is.EqualTo("Score"));
        Assert.That(scan.Select, Is.EqualTo(Select.SPECIFIC_ATTRIBUTES));
        Assert.That(GetProjectedAttributes(scan.ProjectionExpression, scan.ExpressionAttributeNames), Is.EquivalentTo(new[] { "Identifier", "Name" }));
    }

    [Test]
    public async Task Count_Async_WithoutFilter_ScansKeysOnly()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new CountingSearchHandler();

        await handler.Count([], scope.Object, CancellationToken.None);

        var scan = table.Scans.Single();

        Assert.That(scan.FilterExpression, Is.Null);
        Assert.That(scan.Select, Is.EqualTo(Select.SPECIFIC_ATTRIBUTES));
        Assert.That(scan.AttributesToGet, Is.EqualTo(new[] { "Identifier" }));
    }

    [Test]
    public async Task Count_Async_WithHashKeyEquality_QueriesKeysOnly()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new CountingSearchHandler();
        var parameters = new[] { new FilterCriteria("Identifier", 1), new FilterCriteria("Name", "A") };

        var count = await handler.Count(parameters, scope.Object, CancellationToken.None);
        var query = table.Queries.Single();

        Assert.That(count, Is.EqualTo(1));
        Assert.That(query.KeyConditionExpression, Is.EqualTo("#k0_0 = :k0"));
        Assert.That(query.FilterExpression, Is.EqualTo("#f0_0 = :f0"));
        Assert.That(query.Select, Is.EqualTo(Select.SPECIFIC_ATTRIBUTES));
        Assert.That(GetProjectedAttributes(query.ProjectionExpression, query.ExpressionAttributeNames), Is.EqualTo(new[] { "Identifier" }));
    }

    [Test]
    public async Task Count_Async_ReadsEveryPageWithToken()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A"), CreateDocument(2, "B")], [], [CreateDocument(3, "C")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new CountingSearchHandler();
        using var source = new CancellationTokenSource();

        var count = await handler.Count([], scope.Object, source.Token);

        Assert.That(count, Is.EqualTo(3));
        Assert.That(table.Scans, Has.Count.EqualTo(3));
        Assert.That(table.Tokens, Is.All.EqualTo(source.Token));
    }

    private static Document CreateDocument(Int32 identifier, String name)
    {
        return new Document { ["Identifier"] = identifier, ["Name"] = name };
    }

    private static List<String> GetProjectedAttributes(String projection, Dictionary<String, String> names)
    {
        return projection.Split(", ").Select(t => names.TryGetValue(t, out var name) ? name : t).ToList();
    }

    private static SurLaTableDocument ToSurLaTableDocument(Document document)
    {
        return new SurLaTableDocument { Identifier = document["Identifier"].AsInt(), Name = document["Name"].AsString() };
    }

    private sealed class CountingSearchHandler : SearchHandler<SurLaTableDocument, Int32, IDynamoDBContext>
    {
        public Task<Int32> Count(IReadOnlyCollection<FilterCriteria> parameters, IDynamoDBContext scope, CancellationToken cancellationToken)
        {
            return DoCount(parameters, scope, cancellationToken);
        }
    }

    public class SurLaTableDocument : IDomainEntity<Int32>
    {
        public Int32 Identifier { get; set; }

        public Boolean IsActive { get; set; }

        public String Name { get; set; } = String.Empty;

        public Int32 Score { get; set; }
    }
}
