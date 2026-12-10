using System.Data;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.SqlServer.UnitTests.Handlers.Write;

public class WriteHandlerTests
{
    private static readonly SqlGenerator<OrderRecord> Generator = new();

    [Test]
    public void Create_WithValueObjectIdentifier_SendsGeneratedInsertWithRecordValues()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, OrderMapping.CreateMapper());

        var result = handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Does.StartWith(Generator.GenerateInsertCommand().Split(Environment.NewLine)[0]));
            Assert.That(result.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.ValueOf("Name"), Is.EqualTo("Spring catalogue"));
            Assert.That(command.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
            Assert.That(command.Parameter("DueOn").DbType, Is.EqualTo(DbType.Date));
            Assert.That(command.ValueOf("ShippedOn"), Is.EqualTo(new DateTime(2026, 3, 12)));
            Assert.That(command.ValueOf("CutoffAt"), Is.EqualTo(new TimeSpan(16, 45, 0)));
            Assert.That(command.ValueOf("AccessRoleIds1"), Is.EqualTo(OrderMapping.FirstRoleId));
            Assert.That(command.ValueOf("AccessRoleIds2"), Is.EqualTo(OrderMapping.SecondRoleId));
        });
    }

    [Test]
    public async Task CreateAsync_WithValueObjectIdentifier_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, OrderMapping.CreateMapper());

        var result = await handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
            Assert.That(result.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
        });
    }

    [Test]
    public void Get_WithValueObjectIdentifier_SendsGeneratedGetByKeyQuery()
    {
        var connection = new RecordingDbConnection();
        var handler = new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), OrderMapping.CreateMapper());

        handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(Generator.GenerateGetByKeyQuery()));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Id" }));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.Parameter("Id").DbType, Is.EqualTo(DbType.Guid));
        });
    }

    [Test]
    public async Task GetAsync_WithValueObjectIdentifier_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();
        var handler = new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), OrderMapping.CreateMapper());

        await handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(Generator.GenerateGetByKeyQuery()));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void GetList_WithMoreValuesThanParameterLimit_BindsOneJsonParameter()
    {
        var connection = new RecordingDbConnection();
        var handler = new RetrievalHandler<Ticket, Int32, IDbTransaction>(new SqlGenerator<Ticket>());

        handler.GetList([new FilterCriteria("Identifier", FilterOperation.In, Enumerable.Range(1, 3000).ToArray())], connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(command.CommandText, Does.Contain("openjson(@p0)"));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "p0" }));
        }
    }

    [Test]
    public void Get_WithIdentifierConverter_BindsConvertedKey()
    {
        var connection = new RecordingDbConnection();
        var handler = new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, OrderMapping.CreateMapper(), t => t.Value);

        handler.Get(new OrderKey(OrderMapping.OrderId), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
    }

    [Test]
    public void Revise_WithValueObjectIdentifier_SendsGeneratedUpdateWithRecordValues()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, OrderMapping.CreateMapper());

        handler.Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Does.StartWith(Generator.GenerateUpdateCommand().Split(Environment.NewLine)[0]));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
            Assert.That(command.ParameterNames, Has.None.EqualTo("CreationMoment"));
            Assert.That(command.ValueOf("AccessRoleIds1"), Is.EqualTo(OrderMapping.FirstRoleId));
            Assert.That(command.ValueOf("AccessRoleIds2"), Is.EqualTo(OrderMapping.SecondRoleId));
        });
    }

    [Test]
    public async Task ReviseAsync_WithValueObjectIdentifier_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, OrderMapping.CreateMapper());

        await handler.Revise(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
    }

    [Test]
    public void Delete_WithValueObjectIdentifier_SendsGeneratedDeleteWithKeyOnly()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, OrderMapping.CreateMapper());

        handler.Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(Generator.GenerateDeleteCommand()));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Id" }));
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
        });
    }

    [Test]
    public async Task DeleteAsync_WithValueObjectIdentifier_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var handler = new PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, OrderMapping.CreateMapper());

        await handler.Delete(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(Generator.GenerateDeleteCommand()));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public async Task StockHandlers_RoundTripValueObjectIdentifierWithoutSubclasses()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var transaction = connection.BeginRecordingTransaction();
        var mapper = OrderMapping.CreateMapper();
        var key = new OrderKey(OrderMapping.OrderId);
        var order = OrderMapping.CreateOrder();

        await new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, mapper).Create(order, transaction, CancellationToken.None);
        await new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), mapper).Get(key, transaction, CancellationToken.None);
        await new RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, mapper).Revise(order with { Name = "Summer catalogue" }, transaction, CancellationToken.None);
        await new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), mapper).Get(key, transaction, CancellationToken.None);
        await new PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, mapper).Delete(order, transaction, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Select(t => t.CommandText.Split(' ')[0]), Is.EqualTo(new[] { "insert", "select", "update", "select", "delete" }));
            Assert.That(connection.Commands.Select(t => t.ValueOf("Id")), Has.All.EqualTo(OrderMapping.OrderId));
            Assert.That(connection.Commands[2].ValueOf("Name"), Is.EqualTo("Summer catalogue"));
            Assert.That(connection.Commands.Select(t => t.Transaction), Has.All.SameAs(transaction));
        });
    }

    [Test]
    public void Create_WithGeneratedKey_SendsInsertThatReturnsKeyAndAssignsIt()
    {
        var connection = new RecordingDbConnection { ScalarResult = 42 };
        var generator = new SqlGenerator<Ticket>();
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(generator);

        var result = handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(generator.GenerateInsertCommand()));
            Assert.That(result.Identifier, Is.EqualTo(42));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Name" }));
        });
    }

    [Test]
    public async Task CreateAsync_WithGeneratedKey_AssignsKeyAndPassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection { ScalarResult = 42 };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(new SqlGenerator<Ticket>());

        var result = await handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(42));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void Get_WithEntityAsRecord_FiltersByIdentifier()
    {
        var connection = new RecordingDbConnection();
        var generator = new SqlGenerator<Ticket>();
        var handler = new RetrievalHandler<Ticket, Int32, IDbTransaction>(generator);

        handler.Get(42, connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(generator.GenerateGetByKeyQuery()));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Identifier" }));
            Assert.That(command.ValueOf("Identifier"), Is.EqualTo(42));
        });
    }

    [Test]
    public void Revise_WithEntityAsRecord_UpdatesByIdentifier()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var generator = new SqlGenerator<Ticket>();
        var handler = new RevisionHandler<Ticket, Int32, IDbTransaction>(generator);

        handler.Revise(new Ticket { Identifier = 42, Name = "Refund" }, connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(generator.GenerateUpdateCommand()));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Name", "Identifier" }));
            Assert.That(command.ValueOf("Identifier"), Is.EqualTo(42));
        });
    }

    [Test]
    public void Delete_WithEntityAsRecord_DeletesByIdentifier()
    {
        var connection = new RecordingDbConnection { ScalarResult = 1 };
        var generator = new SqlGenerator<Ticket>();
        var handler = new PhysicalDeletionHandler<Ticket, Int32, IDbTransaction>(generator);

        handler.Delete(new Ticket { Identifier = 42, Name = "Refund" }, connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.CommandText, Is.EqualTo(generator.GenerateDeleteCommand()));
            Assert.That(command.ParameterNames, Is.EqualTo(new[] { "Identifier" }));
            Assert.That(command.ValueOf("Identifier"), Is.EqualTo(42));
        });
    }

    [Test]
    public void Create_WhenInsertReportsNoRows_ThrowsCreationException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 1, ScalarResult = 0 };
        var handler = new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(Generator, null, OrderMapping.CreateMapper());

        Assert.Throws<CreationException<Order>>(() => handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));
    }

    [Test]
    public void Create_WhenGeneratedKeyIsZero_ThrowsCreationException()
    {
        var connection = new RecordingDbConnection { ScalarResult = 0 };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(new SqlGenerator<Ticket>());

        Assert.Throws<CreationException<Ticket>>(() => handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction()));
    }

    [Test]
    public void Revise_WhenOnlyTriggerRowsAreAffected_ThrowsRevisionException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 3, ScalarResult = 0 };
        var handler = new RevisionHandler<Ticket, Int32, IDbTransaction>(new SqlGenerator<Ticket>());

        Assert.Throws<RevisionException<Ticket, Int32>>(() => handler.Revise(new Ticket { Identifier = 42, Name = "Refund" }, connection.BeginRecordingTransaction()));
    }

    [Test]
    public async Task DeleteAsync_WhenRowCountIsSuppressed_Succeeds()
    {
        var connection = new RecordingDbConnection { RowsAffected = -1, ScalarResult = 1 };
        var handler = new PhysicalDeletionHandler<Ticket, Int32, IDbTransaction>(new SqlGenerator<Ticket>());

        await handler.Delete(new Ticket { Identifier = 42, Name = "Refund" }, connection.BeginRecordingTransaction(), CancellationToken.None);

        Assert.That(connection.Commands, Has.Count.EqualTo(1));
    }

    [Table("tickets")]
    public record Ticket : DomainEntityBase<Int32>, ICreationMoment, IRevisionMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        [NotMapped]
        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
