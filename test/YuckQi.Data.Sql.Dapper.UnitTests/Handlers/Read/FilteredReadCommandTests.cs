using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers.Read;

public class FilteredReadCommandTests
{
    private const String CountQuery = "count query";
    private const String GetQuery = "get query";
    private const String SearchQuery = "search query";

    private static readonly FilterCriteria[] Filter = [new("Name", "Spring catalogue")];

    [Test]
    public async Task GetAsync_ByFilter_PassesCancellationTokenAndFilterValues()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateRetrievalHandler().Get(Filter, connection.BeginRecordingTransaction(), source.Token);

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(GetQuery));
            Assert.That(command.ValueOf("p0"), Is.EqualTo("Spring catalogue"));
            Assert.That(command.CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public async Task GetListAsync_ByFilter_PassesCancellationTokenAndFilterValues()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateRetrievalHandler().GetList(Filter, connection.BeginRecordingTransaction(), source.Token);

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(GetQuery));
            Assert.That(command.ValueOf("p0"), Is.EqualTo("Spring catalogue"));
            Assert.That(command.CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public async Task SearchAsync_PassesCancellationTokenToSearchAndCount()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateSearchHandler().Search(Filter, new Page(1, 10), [], connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Select(t => t.CommandText), Is.EquivalentTo(new[] { SearchQuery, CountQuery }));
            Assert.That(connection.Commands.Select(t => t.CancellationToken), Has.All.EqualTo(source.Token));
            Assert.That(connection.Commands.Select(t => t.ValueOf("p0")), Has.All.EqualTo("Spring catalogue"));
        });
    }

    [Test]
    public void Get_ByFilter_SendsQueryInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateRetrievalHandler().Get(Filter, transaction);

        Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
    }

    [Test]
    public void GetList_ByFilter_SendsQueryInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateRetrievalHandler().GetList(Filter, transaction);

        Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
    }

    [Test]
    public void Search_SendsSearchAndCountInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateSearchHandler().Search(Filter, new Page(1, 10), [], transaction);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Select(t => t.CommandText), Is.EquivalentTo(new[] { SearchQuery, CountQuery }));
            Assert.That(connection.Commands.Select(t => t.Transaction), Has.All.SameAs(transaction));
        });
    }

    private static ISqlGenerator<OrderRecord> CreateSqlGenerator()
    {
        var generator = new Mock<ISqlGenerator<OrderRecord>>();

        generator.Setup(t => t.DbTypeMap).Returns(new DbTypeMap(new Dictionary<Type, DbType>()));
        generator.Setup(t => t.GenerateCountQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>())).Returns(CountQuery);
        generator.Setup(t => t.GenerateGetQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>?>())).Returns(GetQuery);
        generator.Setup(t => t.GenerateSearchQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>(), It.IsAny<IPage>(), It.IsAny<IReadOnlyList<SortCriteria>>())).Returns(SearchQuery);

        return generator.Object;
    }

    private static RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateRetrievalHandler()
    {
        return new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(CreateSqlGenerator(), OrderMapping.CreateMapper());
    }

    private static SearchHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateSearchHandler()
    {
        return new SearchHandler<Order, OrderKey, IDbTransaction, OrderRecord>(CreateSqlGenerator(), OrderMapping.CreateMapper());
    }
}
