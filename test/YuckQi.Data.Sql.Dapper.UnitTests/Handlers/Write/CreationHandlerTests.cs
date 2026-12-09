using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Exceptions;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers.Write;

public class CreationHandlerTests
{
    private const String InsertCommand = "insert command";

    private static readonly IReadOnlyDictionary<Type, DbType> DbTypeMap = new Dictionary<Type, DbType>
    {
        { typeof(DateOnly), DbType.Date },
        { typeof(TimeOnly), DbType.Time }
    };

    [Test]
    public void Create_SendsGeneratedInsertCommand()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(InsertCommand));
    }

    [Test]
    public void Create_BindsRecordValues()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var command = connection.Commands.Single();

        Assert.Multiple(() =>
        {
            Assert.That(command.ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(command.ValueOf("Name"), Is.EqualTo("Spring catalogue"));
            Assert.That(command.ValueOf("DueOn"), Is.EqualTo(new DateTime(2026, 3, 14)));
            Assert.That(command.ValueOf("ShippedOn"), Is.EqualTo(new DateTime(2026, 3, 12)));
            Assert.That(command.ValueOf("CutoffAt"), Is.EqualTo(new TimeSpan(16, 45, 0)));
            Assert.That(command.ValueOf("SearchText"), Is.EqualTo("spring catalogue"));
            Assert.That(command.ValueOf("AccessRoleIds1"), Is.EqualTo(OrderMapping.FirstRoleId));
            Assert.That(command.ValueOf("AccessRoleIds2"), Is.EqualTo(OrderMapping.SecondRoleId));
        });
    }

    [Test]
    public void Create_DoesNotBindColumnsExcludedFromInsert()
    {
        var connection = new RecordingDbConnection();

        CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().ParameterNames, Has.None.AnyOf("ArchivedAt", "Summary", "Scratch"));
    }

    [Test]
    public void Create_SendsCommandInScopeTransaction()
    {
        var connection = new RecordingDbConnection();
        var transaction = connection.BeginRecordingTransaction();

        CreateHandler().Create(OrderMapping.CreateOrder(), transaction);

        Assert.That(connection.Commands.Single().Transaction, Is.SameAs(transaction));
    }

    [Test]
    public void Create_ReturnsEntityWithAssignedIdentifier()
    {
        var connection = new RecordingDbConnection();

        var result = CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        Assert.That(result.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
    }

    [Test]
    public async Task CreateAsync_PassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection();

        await CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), source.Token);

        Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
    }

    [Test]
    public async Task CreateAsync_SendsGeneratedInsertCommandAndReturnsIdentifier()
    {
        var connection = new RecordingDbConnection();

        var result = await CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(InsertCommand));
            Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(OrderMapping.OrderId));
            Assert.That(result.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
        });
    }

    [Test]
    public void Create_WhenNoRowIsInserted_ThrowsCreationException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        Assert.Throws<CreationException<Order>>(() => CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));
    }

    [Test]
    public async Task CreateAsync_WhenNoRowIsInserted_ThrowsCreationException()
    {
        var connection = new RecordingDbConnection { RowsAffected = 0 };

        await Assert.ThrowsAsync<CreationException<Order>>(() => CreateHandler().Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));
    }

    [Test]
    public void Create_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = Assert.Throws<RecordMappingException<Order, OrderRecord>>(() => handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction()));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("create Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public async Task CreateAsync_WhenMappingReturnsNull_ThrowsRecordMappingException()
    {
        var connection = new RecordingDbConnection();
        var handler = CreateHandler(OrderMapping.CreateNullMapper());

        var exception = await Assert.ThrowsAsync<RecordMappingException<Order, OrderRecord>>(() => handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction(), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Does.Contain("create Order").And.Contain(nameof(OrderRecord)).And.Contain("returned null"));
            Assert.That(connection.Commands, Is.Empty);
        });
    }

    [Test]
    public void Create_WithNullScope_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CreateHandler().Create(OrderMapping.CreateOrder(), null));
    }

    [Test]
    public async Task CreateAsync_WithNullScope_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateHandler().Create(OrderMapping.CreateOrder(), null, CancellationToken.None));
    }


    [Test]
    public void Create_WithRequiredIntegerKey_InsertsKeyAndReturnsEntityIdentifier()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Widget, Int32, IDbTransaction>(CreateSqlGenerator<Widget>(), DbTypeMap);

        var result = handler.Create(new Widget { Identifier = 7, Name = "Sprocket" }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(7));
            Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(7));
            Assert.That(connection.Commands.Single().ValueOf("Name"), Is.EqualTo("Sprocket"));
        });
    }

    [Test]
    public void Create_WithEntityAsRecordAndGuidIdentifier_InsertsIdentifierAsKey()
    {
        var connection = new RecordingDbConnection();
        var identifier = Guid.NewGuid();
        var handler = new CreationHandler<Badge, Guid, IDbTransaction>(CreateSqlGenerator<Badge>(), DbTypeMap);

        var result = handler.Create(new Badge { Identifier = identifier, Name = "Gold" }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(identifier));
            Assert.That(connection.Commands.Single().ParameterNames, Is.EquivalentTo(new[] { "Name", "Identifier" }));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(identifier));
        });
    }

    [Test]
    public void Create_WithEntityAsRecordAndEmptyGuidIdentifier_AssignsAndReturnsNewKey()
    {
        var connection = new RecordingDbConnection();
        var badge = new Badge { Name = "Gold" };
        var handler = new CreationHandler<Badge, Guid, IDbTransaction>(CreateSqlGenerator<Badge>(), DbTypeMap);

        var result = handler.Create(badge, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.Identifier.Version, Is.EqualTo(7));
            Assert.That(badge.Identifier, Is.EqualTo(result.Identifier));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(result.Identifier));
        });
    }

    [Test]
    public async Task CreateAsync_WithEntityAsRecordAndEmptyGuidIdentifier_AssignsAndReturnsNewKey()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Badge, Guid, IDbTransaction>(CreateSqlGenerator<Badge>(), DbTypeMap);

        var result = await handler.Create(new Badge { Name = "Gold" }, connection.BeginRecordingTransaction(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.Not.EqualTo(Guid.Empty));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(result.Identifier));
        });
    }

    [Test]
    public void Create_WithEmptyGuidIdentifierAndDefaultIdentifierAllowed_InsertsEmptyGuid()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Badge, Guid, IDbTransaction>(CreateSqlGenerator<Badge>(), DbTypeMap, new CreationOptions<Guid>(allowDefaultIdentifier: true));

        var result = handler.Create(new Badge { Name = "Gold" }, connection.BeginRecordingTransaction());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier, Is.EqualTo(Guid.Empty));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(Guid.Empty));
        }
    }

    [Test]
    public async Task CreateAsync_WithEmptyGuidIdentifierAndDefaultIdentifierAllowed_InsertsEmptyGuid()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Badge, Guid, IDbTransaction>(CreateSqlGenerator<Badge>(), DbTypeMap, new CreationOptions<Guid>(allowDefaultIdentifier: true));

        var result = await handler.Create(new Badge { Name = "Gold" }, connection.BeginRecordingTransaction(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Identifier, Is.EqualTo(Guid.Empty));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(Guid.Empty));
        }
    }

    [Test]
    public void Create_WithEntityAsRecordAndEmptyValueObjectIdentifier_AssignsAndWrapsNewKey()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Voucher, OrderKey, IDbTransaction>(CreateSqlGenerator<Voucher>(), DbTypeMap);

        var result = handler.Create(new Voucher { Name = "Gift" }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier.Value, Is.Not.EqualTo(Guid.Empty));
            Assert.That(connection.Commands.Single().ValueOf("Identifier"), Is.EqualTo(result.Identifier.Value));
        });
    }

    [Test]
    public void Create_WithMappedRecordAndEmptyGuidKey_ReturnsAssignedKey()
    {
        var connection = new RecordingDbConnection();

        var result = CreateHandler().Create(OrderMapping.CreateOrder() with { Identifier = default }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier.Value, Is.Not.EqualTo(Guid.Empty));
            Assert.That(connection.Commands.Single().ValueOf("Id"), Is.EqualTo(result.Identifier.Value));
        });
    }

    [Test]
    public void Create_WithGeneratedKey_ReturnsScalarKeyFromDatabase()
    {
        var connection = new RecordingDbConnection { ScalarResult = 42L };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(CreateSqlGenerator<Ticket>(), DbTypeMap);

        var result = handler.Create(new Ticket { Identifier = 7, Name = "Refund" }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(42));
            Assert.That(connection.Commands.Single().CommandText, Is.EqualTo(InsertCommand));
            Assert.That(connection.Commands.Single().ParameterNames, Is.EqualTo(new[] { "Name" }));
        });
    }

    [Test]
    public async Task CreateAsync_WithGeneratedKey_ReturnsScalarKeyAndPassesCancellationToken()
    {
        using var source = new CancellationTokenSource();
        var connection = new RecordingDbConnection { ScalarResult = 42L };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(CreateSqlGenerator<Ticket>(), DbTypeMap);

        var result = await handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction(), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(42));
            Assert.That(connection.Commands.Single().CancellationToken, Is.EqualTo(source.Token));
        });
    }

    [Test]
    public void Create_WithGeneratedKeyAndValueObjectIdentifier_WrapsReturnedKey()
    {
        var connection = new RecordingDbConnection { ScalarResult = 42L };
        var handler = new CreationHandler<Parcel, ParcelKey, IDbTransaction>(CreateSqlGenerator<Parcel>(), DbTypeMap);

        var result = handler.Create(new Parcel { Name = "Books" }, connection.BeginRecordingTransaction());

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(new ParcelKey(42)));
            Assert.That(connection.Commands.Single().ParameterNames, Is.EqualTo(new[] { "Name" }));
        });
    }

    [Test]
    public void Create_WithGeneratedKeyAsOutputParameter_ReturnsOutputValue()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(CreateSqlGenerator<Ticket>(GeneratedKeyRetrieval.OutputParameter), DbTypeMap);

        connection.OutputValues["Identifier"] = new ProviderDecimal(42M);

        var result = handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction());

        var output = connection.Commands.Single().Parameter("Identifier");

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(42));
            Assert.That(output.Direction, Is.EqualTo(ParameterDirection.Output));
            Assert.That(output.DbType, Is.EqualTo(DbType.Int32));
        });
    }

    [Test]
    public async Task CreateAsync_WithGeneratedKeyAsOutputParameter_ReturnsOutputValue()
    {
        var connection = new RecordingDbConnection();
        var handler = new CreationHandler<Parcel, ParcelKey, IDbTransaction>(CreateSqlGenerator<Parcel>(GeneratedKeyRetrieval.OutputParameter), DbTypeMap);

        connection.OutputValues["Identifier"] = 42M;

        var result = await handler.Create(new Parcel { Name = "Books" }, connection.BeginRecordingTransaction(), CancellationToken.None);

        Assert.That(result.Identifier, Is.EqualTo(new ParcelKey(42)));
    }

    [Test]
    public void Create_WithGeneratedKeyAsOutputParameterAndMappedDbType_UsesMappedDbTypeAndSize()
    {
        var connection = new RecordingDbConnection();
        var dbTypeMap = new Dictionary<Type, DbType> { { typeof(Guid), DbType.Binary } };
        var handler = new CreationHandler<Order, OrderKey, IDbTransaction, GeneratedOrderRecord>(CreateSqlGenerator<GeneratedOrderRecord>(GeneratedKeyRetrieval.OutputParameter), dbTypeMap, null, CreateGeneratedOrderMapper());

        connection.OutputValues["Id"] = OrderMapping.OrderId.ToByteArray();

        var result = handler.Create(OrderMapping.CreateOrder(), connection.BeginRecordingTransaction());

        var output = connection.Commands.Single().Parameter("Id");

        Assert.Multiple(() =>
        {
            Assert.That(result.Identifier, Is.EqualTo(new OrderKey(OrderMapping.OrderId)));
            Assert.That(output.DbType, Is.EqualTo(DbType.Binary));
            Assert.That(output.Size, Is.EqualTo(2000));
        });
    }

    [Test]
    public void Create_WithGeneratedKey_WhenNoKeyIsReturned_ThrowsCreationException()
    {
        var connection = new RecordingDbConnection { ScalarResult = null };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(CreateSqlGenerator<Ticket>(), DbTypeMap);

        Assert.Throws<CreationException<Ticket>>(() => handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction()));
    }

    [Test]
    public void Create_WithGeneratedKey_WhenKeyCannotBeConverted_ThrowsDescriptiveInvalidOperationException()
    {
        var connection = new RecordingDbConnection { ScalarResult = Guid.NewGuid() };
        var handler = new CreationHandler<Ticket, Int32, IDbTransaction>(CreateSqlGenerator<Ticket>(), DbTypeMap);

        var exception = Assert.Throws<InvalidOperationException>(() => handler.Create(new Ticket { Name = "Refund" }, connection.BeginRecordingTransaction()));

        Assert.That(exception?.Message, Does.Contain("generated key (Guid)").And.Contain(nameof(Ticket)).And.Contain(nameof(Int32)));
    }

    [Test]
    public void Create_WithGeneratedKey_WhenValueObjectHasNoMatchingConstructor_ThrowsDescriptiveInvalidOperationException()
    {
        var connection = new RecordingDbConnection { ScalarResult = 42 };
        var handler = new CreationHandler<Locker, LockerKey, IDbTransaction>(CreateSqlGenerator<Locker>(), DbTypeMap);

        var exception = Assert.Throws<InvalidOperationException>(() => handler.Create(new Locker { Name = "North" }, connection.BeginRecordingTransaction()));

        Assert.That(exception?.Message, Does.Contain(nameof(LockerKey)).And.Contain("public constructor"));
    }

    private static CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord> CreateHandler(IMapper? mapper = null)
    {
        return new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(CreateSqlGenerator<OrderRecord>(), DbTypeMap, null, mapper ?? OrderMapping.CreateMapper());
    }

    private static IMapper CreateGeneratedOrderMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<GeneratedOrderRecord>(It.IsAny<Object>())).Returns<Object>(t => new GeneratedOrderRecord { Name = ((Order) t).Name });

        return mapper.Object;
    }

    private static ISqlGenerator<TRecord> CreateSqlGenerator<TRecord>(GeneratedKeyRetrieval retrieval = GeneratedKeyRetrieval.Scalar)
    {
        var generator = new Mock<ISqlGenerator<TRecord>>();

        generator.Setup(t => t.GenerateInsertCommand()).Returns(InsertCommand);
        generator.Setup(t => t.GeneratedKeyRetrieval).Returns(retrieval);
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return generator.Object;
    }

    public record Widget : DomainEntityBase<Int32>, ICreationMoment
    {
        [Key]
        [Required]
        public Int32 Id { get => Identifier; set => Identifier = value; }

        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public record Badge : DomainEntityBase<Guid>, ICreationMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public record Voucher : DomainEntityBase<OrderKey>, ICreationMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public record Ticket : DomainEntityBase<Int32>, ICreationMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public record Parcel : DomainEntityBase<ParcelKey>, ICreationMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public readonly record struct ParcelKey(Int32 Value);

    public record Locker : DomainEntityBase<LockerKey>, ICreationMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }

    public readonly record struct LockerKey
    {
        public Int32 Value { get; init; }
    }

    public readonly record struct ProviderDecimal(Decimal Value)
    {
        public Boolean IsNull => false;
    }

    [Table("orders")]
    public class GeneratedOrderRecord
    {
        [IgnoreInsert]
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
