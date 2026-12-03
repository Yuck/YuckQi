using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers.Write;

public class PhysicalDeletionHandlerTests
{
    private const String DeleteCommand = "delete command";

    private static readonly IReadOnlyDictionary<Type, DbType> DbTypeMap = new Dictionary<Type, DbType> { { typeof(Guid), DbType.Guid } };

    [Test]
    public void Delete_SendsGeneratedDeleteCommandWithKeyOnly()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(DeleteCommand));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Id" }));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.Parameter("Id").DbType, Is.EqualTo(DbType.Guid));
        });
    }

    [Test]
    public void Delete_SendsCommandInScopeTransactionAndReturnsEntity()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();
        var order = OrderMapping.CreateOrder();

        var result = CreateHandler().Delete(order, transaction);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
            Assert.That(result, Is.SameAs(order));
        });
    }

    [Test]
    public async Task DeleteAsync_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateHandler().Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(DeleteCommand));
            Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void Delete_WhenNoRowIsDeleted_ThrowsPhysicalDeletionException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        Assert.Throws<PhysicalDeletionException<Order, OrderKey>>(() => CreateHandler().Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));
    }

    [Test]
    public async Task DeleteAsync_WhenNoRowIsDeleted_ThrowsPhysicalDeletionException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        await Assert.ThrowsAsync<PhysicalDeletionException<Order, OrderKey>>(() => CreateHandler().Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));
    }

    [Test]
    public void Delete_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = Assert.Throws<RecordMappingException<Order, OrderRecord>>(() => handler.Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("delete Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public async Task DeleteAsync_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = await Assert.ThrowsAsync<RecordMappingException<Order, OrderRecord>>(() => handler.Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("delete Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public void Delete_WithNullScope_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateHandler().Delete(OrderMapping.CreateOrder(), null));
    }

    [Test]
    public async Task DeleteAsync_WithNullScope_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateHandler().Delete(OrderMapping.CreateOrder(), null, CancellationToken.None));
    }

    private static PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateHandler(IMapper? mapper = null)
    {
        var generator = new Mock<ISqlGenerator>();

        generator.Setup(t => t.GenerateDeleteCommand()).Returns(DeleteCommand);
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return new PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(generator.Object, DbTypeMap, mapper ?? OrderMapping.CreateMapper());
    }
}
