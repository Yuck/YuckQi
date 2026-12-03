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

public class RevisionHandlerTests
{
    private const String UpdateCommand = "update command";

    private static readonly IReadOnlyDictionary<Type, DbType> DbTypeMap = new Dictionary<Type, DbType>
    {
        { typeof(DateOnly), DbType.Date },
        { typeof(Guid), DbType.Guid },
        { typeof(TimeOnly), DbType.Time }
    };

    [Test]
    public void Revise_SendsGeneratedUpdateCommand()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(UpdateCommand));
    }

    [Test]
    public void Revise_BindsUpdatableValuesAndKey()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.Parameter("Id").DbType, Is.EqualTo(DbType.Guid));
            Assert.That(command.ValueOf("Name"), Is.EqualTo("Spring catalogue"));
            Assert.That(command.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
            Assert.That(command.ValueOf("CutoffAt"), Is.EqualTo(new TimeSpan(16, 45, 0)));
            Assert.That(command.ValueOf("AccessRoleIds1"), Is.EqualTo(OrderMapping.FirstRoleId));
            Assert.That(command.ValueOf("AccessRoleIds2"), Is.EqualTo(OrderMapping.SecondRoleId));
        });
    }

    [Test]
    public void Revise_DoesNotBindColumnsExcludedFromUpdate()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().ParameterNames, Has.None.AnyOf("CreationMoment", "Summary", "Scratch"));
    }

    [Test]
    public void Revise_SendsCommandInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateHandler().Revise(OrderMapping.CreateOrder(), transaction);

        Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
    }

    [Test]
    public async Task ReviseAsync_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(UpdateCommand));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void Revise_WhenNoRowIsUpdated_ThrowsRevisionException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        Assert.Throws<RevisionException<Order, OrderKey>>(() => CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));
    }

    [Test]
    public async Task ReviseAsync_WhenNoRowIsUpdated_ThrowsRevisionException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        await Assert.ThrowsAsync<RevisionException<Order, OrderKey>>(() => CreateHandler().Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));
    }

    [Test]
    public void Revise_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = Assert.Throws<RecordMappingException<Order, OrderRecord>>(() => handler.Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("revise Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public async Task ReviseAsync_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = await Assert.ThrowsAsync<RecordMappingException<Order, OrderRecord>>(() => handler.Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("revise Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public void Revise_WithNullScope_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateHandler().Revise(OrderMapping.CreateOrder(), null));
    }

    [Test]
    public async Task ReviseAsync_WithNullScope_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateHandler().Revise(OrderMapping.CreateOrder(), null, CancellationToken.None));
    }

    private static RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateHandler(IMapper? mapper = null)
    {
        var generator = new Mock<ISqlGenerator>();

        generator.Setup(t => t.GenerateUpdateCommand()).Returns(UpdateCommand);
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return new RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(generator.Object, DbTypeMap, null, mapper ?? OrderMapping.CreateMapper());
    }
}
