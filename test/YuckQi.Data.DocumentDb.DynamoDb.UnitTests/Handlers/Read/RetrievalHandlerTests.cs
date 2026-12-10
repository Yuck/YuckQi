using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Moq;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Handlers.Read;
using YuckQi.Data.Filtering;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Handlers.Read;

public class RetrievalHandlerTests
{
    [Test]
    public void DefaultConstructor_CreatesInstance()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        Assert.That(handler, Is.Not.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void RangeKeyConstructor_CreatesInstance()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory, RangeKeyFactory);

        Assert.That(handler, Is.Not.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
        Primitive RangeKeyFactory(Int32 t) => t;
    }

    [Test]
    public void MapperConstructor_CreatesInstance()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(HashKeyFactory, null, new Mock<IMapper>().Object);

        Assert.That(handler, Is.Not.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void Get_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Get(1, null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void Get_WithFilterCriteria_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Get(parameters, null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.GetList(null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithFilterCriteria_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.GetList(parameters, null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Get(1, null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WithFilterCriteria_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Get(parameters, null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.GetList(null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithFilterCriteria_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.GetList(parameters, null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void Get_WithObjectParameters_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new { Name = "ABC" };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.Get(parameters, null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WithObjectParameters_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new { Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.Get(parameters, null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithObjectParameters_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new { Name = "ABC" };

        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => handler.GetList(parameters, null);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithObjectParameters_AndNullScope_ThrowsArgumentNullException()
    {
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new { Name = "ABC" };

        await Assert.ThrowsAsync<ArgumentNullException>(Act);

        return;

        Task Act() => handler.GetList(parameters, null, CancellationToken.None);
        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WhenItemIsMissing_ReturnsNull()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        table.SetItem(null);

        var result = await handler.Get(1, scope.Object, CancellationToken.None);

        Assert.That(result, Is.Null);
        Assert.That(table.GetItems.Single().Key["Identifier"].N, Is.EqualTo("1"));
        scope.Verify(t => t.FromDocument<SurLaTableDocument>(It.IsAny<Document>()), Times.Never);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void Get_WhenItemIsMissing_ReturnsNull()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        table.SetItem(null);

        var result = handler.Get(1, scope.Object);

        Assert.That(result, Is.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WhenItemExists_ReturnsEntity()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        table.SetItem(CreateDocument(7, "ABC"));

        var result = await handler.Get(7, scope.Object, CancellationToken.None);

        Assert.That(result?.Name, Is.EqualTo("ABC"));
        Assert.That(table.GetItems.Single().Key["Identifier"].N, Is.EqualTo("7"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WithRangeKey_ReadsItemByHashAndRangeKey()
    {
        var table = new TableMock("Identifier", "Name");
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory, RangeKeyFactory);

        table.SetItem(CreateDocument(7, "R7"));

        var result = await handler.Get(7, scope.Object, CancellationToken.None);
        var key = table.GetItems.Single().Key;

        Assert.That(result?.Name, Is.EqualTo("R7"));
        Assert.That(key["Identifier"].N, Is.EqualTo("7"));
        Assert.That(key["Name"].S, Is.EqualTo("R7"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
        Primitive RangeKeyFactory(Int32 t) => $"R{t}";
    }

    [Test]
    public async Task Get_Async_WithFilterCriteria_ReturnsSingleMatchAcrossPages()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(3, "ABC")], []);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        var result = await handler.Get(parameters, scope.Object, CancellationToken.None);

        Assert.That(result?.Identifier, Is.EqualTo(3));
        Assert.That(table.Scans, Has.Count.EqualTo(2));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void Get_WithFilterCriteria_StopsReadingAfterSecondMatch()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "ABC")], [CreateDocument(2, "ABC")], [CreateDocument(3, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        Assert.Throws<InvalidOperationException>(() => handler.Get(parameters, scope.Object));
        Assert.That(table.Scans, Has.Count.EqualTo(2));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithoutFilter_ScansEveryPage()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A"), CreateDocument(2, "B")], [CreateDocument(3, "C")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        using var source = new CancellationTokenSource();

        var result = await handler.GetList(scope.Object, source.Token);

        Assert.That(result.Select(t => t.Identifier), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(table.Queries, Is.Empty);
        Assert.That(table.Scans, Has.Count.EqualTo(2));
        Assert.That(table.Scans[0].FilterExpression, Is.Null);
        Assert.That(table.Scans[0].ProjectionExpression, Is.Null);
        Assert.That(table.Scans[0].Select, Is.EqualTo(Select.ALL_ATTRIBUTES));
        Assert.That(table.Scans[1].ExclusiveStartKey, Is.Not.Null);
        Assert.That(table.Tokens, Is.All.EqualTo(source.Token));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithoutFilter_ScansEveryPage()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")], [CreateDocument(2, "B")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);

        var result = handler.GetList(scope.Object);

        Assert.That(result.Select(t => t.Identifier), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(table.Scans, Has.Count.EqualTo(2));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithNonKeyFilter_Scans()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC") };

        var result = await handler.GetList(parameters, scope.Object, CancellationToken.None);
        var scan = table.Scans.Single();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(table.Queries, Is.Empty);
        Assert.That(scan.FilterExpression, Is.EqualTo("#f0_0 = :f0"));
        Assert.That(scan.ExpressionAttributeNames["#f0_0"], Is.EqualTo("Name"));
        Assert.That(scan.ExpressionAttributeValues[":f0"].S, Is.EqualTo("ABC"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithHashKeyEquality_Queries()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", "ABC"), new FilterCriteria("Identifier", 1) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var query = table.Queries.Single();

        Assert.That(table.Scans, Is.Empty);
        Assert.That(query.KeyConditionExpression, Is.EqualTo("#k0_0 = :k0"));
        Assert.That(query.FilterExpression, Is.EqualTo("#f0_0 = :f0"));
        Assert.That(query.ExpressionAttributeNames["#k0_0"], Is.EqualTo("Identifier"));
        Assert.That(query.ExpressionAttributeNames["#f0_0"], Is.EqualTo("Name"));
        Assert.That(query.ExpressionAttributeValues[":k0"].N, Is.EqualTo("1"));
        Assert.That(query.ExpressionAttributeValues[":f0"].S, Is.EqualTo("ABC"));
        Assert.That(query.Select, Is.EqualTo(Select.ALL_ATTRIBUTES));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithHashAndRangeKeyConditions_QueriesWithoutFilter()
    {
        var table = new TableMock("Identifier", "Name", [CreateDocument(1, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", 1), new FilterCriteria("Name", FilterOperation.GreaterThan, "A") };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var query = table.Queries.Single();

        Assert.That(query.KeyConditionExpression, Is.EqualTo("#k0_0 = :k0 AND #k1_0 > :k1"));
        Assert.That(query.FilterExpression, Is.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithHashKeyNotEqual_Scans()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(2, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.NotEqual, 1) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(table.Queries, Is.Empty);
        Assert.That(table.Scans.Single().FilterExpression, Is.EqualTo("#f0_0 <> :f0"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithTwoRangeKeyConditions_ScansWithBothConditions()
    {
        var table = new TableMock("Identifier", "Name", [CreateDocument(1, "B")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", 1), new FilterCriteria("Name", FilterOperation.GreaterThan, "A"), new FilterCriteria("Name", FilterOperation.LessThan, "C") };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(table.Queries, Is.Empty);
        Assert.That(table.Scans.Single().FilterExpression, Is.EqualTo("#f0_0 = :f0 AND #f1_0 > :f1 AND #f2_0 < :f2"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithRenamedProperties_UsesAttributeNames()
    {
        var table = new TableMock("pk", null, [CreateRenamedDocument(1, "A")]);
        var scope = table.CreateScope(ToRenamedDocument);
        var handler = new RetrievalHandler<RenamedDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", 1), new FilterCriteria("Name", "A") };

        var result = await handler.GetList(parameters, scope.Object, CancellationToken.None);
        var query = table.Queries.Single();

        Assert.That(result.Single().Name, Is.EqualTo("A"));
        Assert.That(table.Scans, Is.Empty);
        Assert.That(query.ExpressionAttributeNames["#k0_0"], Is.EqualTo("pk"));
        Assert.That(query.ExpressionAttributeNames["#f0_0"], Is.EqualTo("nm"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithInFilter_ListsEveryValue()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.In, new[] { 1, 2, 3 }) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var scan = table.Scans.Single();

        Assert.That(scan.FilterExpression, Is.EqualTo("#f0_0 IN (:f0_0, :f0_1, :f0_2)"));
        Assert.That(scan.ExpressionAttributeValues[":f0_2"].N, Is.EqualTo("3"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithMoreThanOneHundredInValues_SplitsIntoGroups()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.In, Enumerable.Range(1, 150).ToArray()) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var scan = table.Scans.Single();

        Assert.That(scan.FilterExpression, Does.StartWith("(#f0_0 IN (:f0_0, "));
        Assert.That(scan.FilterExpression, Does.Contain(":f0_99) OR #f0_0 IN (:f0_100, "));
        Assert.That(scan.FilterExpression, Does.EndWith(":f0_149))"));
        Assert.That(scan.ExpressionAttributeValues, Has.Count.EqualTo(150));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithOneShotInValues_EnumeratesThemOnce()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var enumerations = 0;
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.In, ReadIdentifiers()) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(enumerations, Is.EqualTo(1));
        Assert.That(table.Scans.Single().FilterExpression, Is.EqualTo("#f0_0 IN (:f0_0, :f0_1)"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;

        IEnumerable<Int32> ReadIdentifiers()
        {
            enumerations++;

            yield return 1;
            yield return 2;
        }
    }

    [Test]
    public async Task GetList_Async_WithEmptyInFilter_ReturnsEmptyWithoutReading()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Identifier", FilterOperation.In, Array.Empty<Int32>()) };

        var result = await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(result, Is.Empty);
        Assert.That(table.Scans, Is.Empty);
        Assert.That(table.Queries, Is.Empty);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithInFilterOnBytes_ThrowsArgumentException()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new Byte[] { 1, 2 }) };

        Assert.Throws<ArgumentException>(() => handler.GetList(parameters, scope.Object));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithInFilterOnSingleValue_ThrowsArgumentException()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, "ABC") };

        Assert.Throws<ArgumentException>(() => handler.GetList(parameters, scope.Object));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithContainsFilter_UsesContainsFunction()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "ABC")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "B") };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().FilterExpression, Is.EqualTo("contains(#f0_0, :f0)"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithNullEqualFilter_MatchesMissingOrNullAttribute()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", null) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var scan = table.Scans.Single();

        Assert.That(scan.FilterExpression, Is.EqualTo("(attribute_not_exists(#f0_0) OR attribute_type(#f0_0, :f0))"));
        Assert.That(scan.ExpressionAttributeValues[":f0"].S, Is.EqualTo("NULL"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithNullNotEqualFilter_MatchesPresentNonNullAttribute()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, null) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().FilterExpression, Is.EqualTo("(attribute_exists(#f0_0) AND NOT attribute_type(#f0_0, :f0))"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithNullOrderingFilter_ThrowsArgumentException()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.GreaterThan, null) };

        Assert.Throws<ArgumentException>(() => handler.GetList(parameters, scope.Object));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithNestedField_NamesEverySegment()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Address.City", "Scranton") };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var scan = table.Scans.Single();

        Assert.That(scan.FilterExpression, Is.EqualTo("#f0_0.#f0_1 = :f0"));
        Assert.That(scan.ExpressionAttributeNames["#f0_0"], Is.EqualTo("Address"));
        Assert.That(scan.ExpressionAttributeNames["#f0_1"], Is.EqualTo("City"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithTypedValues_KeepsAttributeTypes()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var identifier = Guid.NewGuid();
        var parameters = new[] { new FilterCriteria("Score", 5), new FilterCriteria("Reference", identifier), new FilterCriteria("Price", 9.99m), new FilterCriteria("Day", DayOfWeek.Tuesday) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var values = table.Scans.Single().ExpressionAttributeValues;

        Assert.That(values[":f0"].N, Is.EqualTo("5"));
        Assert.That(values[":f1"].S, Is.EqualTo(identifier.ToString()));
        Assert.That(values[":f2"].N, Is.EqualTo("9.99"));
        Assert.That(values[":f3"].N, Is.EqualTo("2"));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithBooleanValue_ConvertsLikeDefaultContext()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("IsActive", true) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var value = table.Scans.Single().ExpressionAttributeValues[":f0"];

        Assert.That(value.N, Is.EqualTo("1"));
        Assert.That(value.BOOL, Is.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task GetList_Async_WithBooleanValueAndV2Conversion_SendsBool()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext, SurLaTableDocument>(HashKeyFactory, null, null, DynamoDBEntryConversion.V2);
        var parameters = new[] { new FilterCriteria("IsActive", true) };

        await handler.GetList(parameters, scope.Object, CancellationToken.None);

        var value = table.Scans.Single().ExpressionAttributeValues[":f0"];

        Assert.That(value.BOOL, Is.True);
        Assert.That(value.N, Is.Null);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public async Task Get_Async_WithBooleanValueAndV2Conversion_SendsBool()
    {
        var table = new TableMock("Identifier", null, [CreateDocument(1, "A")]);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory, null, DynamoDBEntryConversion.V2);
        var parameters = new[] { new FilterCriteria("IsActive", true) };

        await handler.Get(parameters, scope.Object, CancellationToken.None);

        Assert.That(table.Scans.Single().ExpressionAttributeValues[":f0"].BOOL, Is.True);

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    [Test]
    public void GetList_WithUnconvertibleValue_ThrowsNotSupportedException()
    {
        var table = new TableMock("Identifier", null);
        var scope = table.CreateScope(ToSurLaTableDocument);
        var handler = new RetrievalHandler<SurLaTableDocument, Int32, IDynamoDBContext>(HashKeyFactory);
        var parameters = new[] { new FilterCriteria("Name", new Object()) };

        Assert.Throws<NotSupportedException>(() => handler.GetList(parameters, scope.Object));

        return;

        Primitive HashKeyFactory(Int32 t) => t;
    }

    private static Document CreateDocument(Int32 identifier, String name)
    {
        return new Document { ["Identifier"] = identifier, ["Name"] = name };
    }

    private static Document CreateRenamedDocument(Int32 identifier, String name)
    {
        return new Document { ["pk"] = identifier, ["nm"] = name };
    }

    private static RenamedDocument ToRenamedDocument(Document document)
    {
        return new RenamedDocument { Identifier = document["pk"].AsInt(), Name = document["nm"].AsString() };
    }

    private static SurLaTableDocument ToSurLaTableDocument(Document document)
    {
        return new SurLaTableDocument { Identifier = document["Identifier"].AsInt(), Name = document["Name"].AsString() };
    }

    public class RenamedDocument : IDomainEntity<Int32>
    {
        [DynamoDBHashKey("pk")]
        public Int32 Identifier { get; set; }

        [DynamoDBProperty("nm")]
        public String Name { get; set; } = String.Empty;
    }

    public class SurLaTableAddress
    {
        public String City { get; set; } = String.Empty;
    }

    public class SurLaTableDocument : IDomainEntity<Int32>
    {
        public SurLaTableAddress? Address { get; set; }

        public DayOfWeek Day { get; set; }

        public Int32 Identifier { get; set; }

        public Boolean IsActive { get; set; }

        public String Name { get; set; } = String.Empty;

        public Decimal Price { get; set; }

        public Guid Reference { get; set; }

        public Int32 Score { get; set; }
    }
}
