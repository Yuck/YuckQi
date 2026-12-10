using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Fakes;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers;

public class HandlerDbTypeMapTests
{
    private static readonly Guid GaugeId = new("6f1c2b3a-4d5e-4f60-8a9b-0c1d2e3f4a5b");

    private static readonly IReadOnlyDictionary<Type, DbType> GeneratorMap = new Dictionary<Type, DbType>
    {
        { typeof(Guid), DbType.Binary },
        { typeof(String), DbType.AnsiString }
    };

    private static readonly IReadOnlyDictionary<Type, DbType> ExplicitMap = new Dictionary<Type, DbType>
    {
        { typeof(Guid), DbType.String },
        { typeof(String), DbType.StringFixedLength }
    };

    [Test]
    public void Create_WithoutTypeMap_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new CreationHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator()).Create(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Create_WithOptions_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new CreationHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), new CreationOptions<Guid>()).Create(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Create_WithOptionsAndMapper_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new CreationHandler<Gauge, Guid, IDbTransaction, Gauge>(CreateSqlGenerator(), null, CreateMapper()).Create(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Create_WithTypeMap_UsesGivenTypeMap()
    {
        var connection = new RecordingDbConnection();

        new CreationHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), ExplicitMap).Create(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithExplicitMap(connection.Commands.Single());
    }

    [Test]
    public void Revise_WithoutTypeMap_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RevisionHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), new RevisionOptions(PropertyHandling.Auto)).Revise(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Revise_WithOptionsAndMapper_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RevisionHandler<Gauge, Guid, IDbTransaction, Gauge>(CreateSqlGenerator(), null, CreateMapper()).Revise(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Revise_WithTypeMap_UsesGivenTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RevisionHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), ExplicitMap).Revise(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithExplicitMap(connection.Commands.Single());
    }

    [Test]
    public void Delete_WithoutTypeMap_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new PhysicalDeletionHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator()).Delete(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Delete_WithMapper_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new PhysicalDeletionHandler<Gauge, Guid, IDbTransaction, Gauge>(CreateSqlGenerator(), CreateMapper()).Delete(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Delete_WithTypeMap_UsesGivenTypeMap()
    {
        var connection = new RecordingDbConnection();

        new PhysicalDeletionHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), ExplicitMap).Delete(CreateGauge(), connection.BeginRecordingTransaction());

        AssertBoundWithExplicitMap(connection.Commands.Single());
    }

    [Test]
    public void Get_WithoutTypeMap_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RetrievalHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator()).Get(GaugeId, connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Get_WithIdentifierConverter_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RetrievalHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), t => t).Get(GaugeId, connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Get_WithMapper_UsesGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RetrievalHandler<Gauge, Guid, IDbTransaction, Gauge>(CreateSqlGenerator(), CreateMapper()).Get(GaugeId, connection.BeginRecordingTransaction());

        AssertBoundWithGeneratorMap(connection.Commands.Single());
    }

    [Test]
    public void Get_WithTypeMap_UsesGivenTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RetrievalHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), ExplicitMap).Get(GaugeId, connection.BeginRecordingTransaction());

        AssertBoundWithExplicitMap(connection.Commands.Single());
    }

    [Test]
    public void GetList_WithoutTypeMap_BindsFiltersWithGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new RetrievalHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator()).GetList([new FilterCriteria("Name", "Pressure")], connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Single().Parameter("p0").DbType, Is.EqualTo(DbType.AnsiString));
    }

    [Test]
    public void Search_WithoutTypeMap_BindsFiltersWithGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new SearchHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator()).Search([new FilterCriteria("Name", "Pressure")], new Page(1, 10), [new SortCriteria("Name", SortOrder.Ascending)], connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Select(t => t.Parameter("p0").DbType), Has.All.EqualTo(DbType.AnsiString));
    }

    [Test]
    public void Search_WithMapper_BindsFiltersWithGeneratorTypeMap()
    {
        var connection = new RecordingDbConnection();

        new SearchHandler<Gauge, Guid, IDbTransaction, Gauge>(CreateSqlGenerator(), CreateMapper()).Search([new FilterCriteria("Name", "Pressure")], new Page(1, 10), [new SortCriteria("Name", SortOrder.Ascending)], connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Select(t => t.Parameter("p0").DbType), Has.All.EqualTo(DbType.AnsiString));
    }

    [Test]
    public void Search_WithTypeMap_BindsFiltersWithGivenTypeMap()
    {
        var connection = new RecordingDbConnection();

        new SearchHandler<Gauge, Guid, IDbTransaction>(CreateSqlGenerator(), ExplicitMap).Search([new FilterCriteria("Name", "Pressure")], new Page(1, 10), [new SortCriteria("Name", SortOrder.Ascending)], connection.BeginRecordingTransaction());

        Assert.That(connection.Commands.Select(t => t.Parameter("p0").DbType), Has.All.EqualTo(DbType.StringFixedLength));
    }

    private static void AssertBoundWithGeneratorMap(RecordedCommand command)
    {
        Assert.Multiple(() =>
        {
            Assert.That(command.Parameter("Identifier").DbType, Is.EqualTo(DbType.Binary));
            Assert.That(command.ValueOf("Identifier"), Is.EqualTo(GaugeId.ToByteArray()));
        });
    }

    private static void AssertBoundWithExplicitMap(RecordedCommand command)
    {
        Assert.Multiple(() =>
        {
            Assert.That(command.Parameter("Identifier").DbType, Is.EqualTo(DbType.String));
            Assert.That(command.ValueOf("Identifier"), Is.EqualTo(GaugeId));
        });
    }

    private static Gauge CreateGauge()
    {
        return new Gauge { Identifier = GaugeId, Name = "Pressure" };
    }

    private static IMapper CreateMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<Gauge>(It.IsAny<Object>())).Returns<Object>(t => (Gauge) t);

        return mapper.Object;
    }

    private static ISqlGenerator<Gauge> CreateSqlGenerator()
    {
        var generator = new Mock<ISqlGenerator<Gauge>>();

        generator.Setup(t => t.DbTypeMap).Returns(new DbTypeMap(GeneratorMap));
        generator.Setup(t => t.GenerateCountQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>())).Returns("count");
        generator.Setup(t => t.GenerateDeleteCommand()).Returns("delete");
        generator.Setup(t => t.GenerateGetByKeyQuery()).Returns("get by key");
        generator.Setup(t => t.GenerateGetQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>?>())).Returns("get");
        generator.Setup(t => t.GenerateInsertCommand()).Returns("insert");
        generator.Setup(t => t.GenerateSearchQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>(), It.IsAny<IPage>(), It.IsAny<IReadOnlyList<SortCriteria>>())).Returns("search");
        generator.Setup(t => t.GenerateUpdateCommand()).Returns("update");
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return generator.Object;
    }

    public record Gauge : DomainEntityBase<Guid>, ICreationMoment, IRevisionMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        [NotMapped]
        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
