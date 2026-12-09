using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers.Read;

public class RetrievalHandlerKeyTests
{
    private const String GetByKeyQuery = "get by key query";

    private static readonly IReadOnlyDictionary<Type, DbType> DbTypeMap = new Dictionary<Type, DbType> { { typeof(Guid), DbType.Guid } };

    [Test]
    public void Get_ByIdentifier_SendsGeneratedGetByKeyQuery()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(GetByKeyQuery));
    }

    [Test]
    public void Get_ByValueObjectIdentifier_BindsUnwrappedKey()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Id" }));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.Parameter("Id").DbType, Is.EqualTo(DbType.Guid));
        });
    }

    [Test]
    public void Get_ByIdentifier_SendsQueryInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateHandler().Get(new OrderKey(OrderMapping.OrderId), transaction);

        Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
    }

    [Test]
    public async Task GetAsync_ByIdentifier_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(GetByKeyQuery));
            Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void Get_ByIdentifier_WithNoRow_ReturnsNull()
    {
        var connection = new RecordingDbConnection();

        var result = CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.That(result, Is.Null);
    }

    [Test]
    public void Get_ByIdentifier_MapsReturnedRowIncludingTemporalColumns()
    {
        var connection = new RecordingDbConnection();

        connection.EnqueueResult(CreateOrderRow());

        var result = CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result?.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
            Assert.That(result?.Name, Is.EqualTo("Spring catalogue"));
            Assert.That(result?.DueOn, Is.EqualTo(new DateOnly(2026, 3, 14)));
            Assert.That(result?.ShippedOn, Is.Null);
            Assert.That(result?.CutoffAt, Is.EqualTo(new TimeOnly(16, 45)));
        });
    }

    [Test]
    public async Task GetAsync_ByIdentifier_MapsReturnedRow()
    {
        var connection = new RecordingDbConnection();

        connection.EnqueueResult(CreateOrderRow());

        var result = await CreateHandler().Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction(), CancellationToken.None);

        Assert.That(result?.DueOn, Is.EqualTo(new DateOnly(2026, 3, 14)));
    }

    [Test]
    public void Get_WithIdentifierConverter_BindsConvertedKey()
    {
        var connection = new RecordingDbConnection();
        var converted = Guid.Parse("0f0e0d0c-0b0a-4908-8706-050403020100");
        var handler = CreateHandler(_ => converted);

        handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(converted));
    }

    [Test]
    public void Get_WithIdentifierConverterReturningValueObject_UnwrapsIt()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(t => new { Wrapped = t });

        handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public async Task GetAsync_WithIdentifierConverter_BindsConvertedKey()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(t => t.Value);

        await Assert.DoesNotThrowAsync(() => handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction(), CancellationToken.None));
        Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    private static RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateHandler(Func<OrderKey, Object?>? identifierConverter = null)
    {
        var generator = new Mock<ISqlGenerator<OrderRecord>>();

        generator.Setup(t => t.GenerateGetByKeyQuery()).Returns(GetByKeyQuery);
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(generator.Object, DbTypeMap, OrderMapping.CreateMapper(), identifierConverter);
    }

    private static DataTable CreateOrderRow()
    {
        var table = new DataTable();

        table.Columns.Add("Id", typeof(Guid));
        table.Columns.Add("Name", typeof(String));
        table.Columns.Add("DueOn", typeof(DateOnly));
        table.Columns.Add("ShippedOn", typeof(DateOnly));
        table.Columns.Add("CutoffAt", typeof(TimeOnly));
        table.Rows.Add(OrderMapping.OrderId, "Spring catalogue", new DateOnly(2026, 3, 14), DBNull.Value, new TimeOnly(16, 45));

        return table;
    }
}
