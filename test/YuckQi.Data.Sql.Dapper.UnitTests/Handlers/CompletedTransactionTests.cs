using System.Data;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Write.Options;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Abstract.Interfaces;
using YuckQi.Data.Sql.Dapper.Exceptions;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers;

public class CompletedTransactionTests
{
    [Test]
    public void Create_WithCompletedTransaction_ThrowsCompletedTransactionException()
    {
        var handler = new CreationHandler<Meter, Guid, IDbTransaction>(CreateSqlGenerator());

        Assert.Throws<CompletedTransactionException>(() => handler.Create(CreateMeter(), CreateCompletedTransaction()));
    }

    [Test]
    public void Revise_WithCompletedTransaction_ThrowsCompletedTransactionException()
    {
        var handler = new RevisionHandler<Meter, Guid, IDbTransaction>(CreateSqlGenerator(), new RevisionOptions(PropertyHandling.Auto));

        Assert.Throws<CompletedTransactionException>(() => handler.Revise(CreateMeter(), CreateCompletedTransaction()));
    }

    [Test]
    public void Delete_WithCompletedTransaction_ThrowsCompletedTransactionException()
    {
        var handler = new PhysicalDeletionHandler<Meter, Guid, IDbTransaction>(CreateSqlGenerator());

        Assert.Throws<CompletedTransactionException>(() => handler.Delete(CreateMeter(), CreateCompletedTransaction()));
    }

    [Test]
    public void Get_WithCompletedTransaction_ThrowsCompletedTransactionException()
    {
        var handler = new RetrievalHandler<Meter, Guid, IDbTransaction>(CreateSqlGenerator());

        Assert.Throws<CompletedTransactionException>(() => handler.Get(Guid.NewGuid(), CreateCompletedTransaction()));
    }

    [Test]
    public void Search_WithCompletedTransaction_ThrowsCompletedTransactionException()
    {
        var handler = new SearchHandler<Meter, Guid, IDbTransaction>(CreateSqlGenerator());

        Assert.Throws<CompletedTransactionException>(() => handler.Search([], new Page(1, 10), [], CreateCompletedTransaction()));
    }

    private static IDbTransaction CreateCompletedTransaction()
    {
        var transaction = new Mock<IDbTransaction>();

        transaction.Setup(t => t.Connection).Returns((IDbConnection?) null);

        return transaction.Object;
    }

    private static Meter CreateMeter()
    {
        return new Meter { Identifier = Guid.NewGuid(), Name = "Flow" };
    }

    private static ISqlGenerator<Meter> CreateSqlGenerator()
    {
        var generator = new Mock<ISqlGenerator<Meter>>();

        generator.Setup(t => t.DbTypeMap).Returns(new DbTypeMap(new Dictionary<Type, DbType>()));
        generator.Setup(t => t.GenerateCountQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>())).Returns("count");
        generator.Setup(t => t.GenerateDeleteCommand()).Returns("delete");
        generator.Setup(t => t.GenerateGetByKeyQuery()).Returns("get by key");
        generator.Setup(t => t.GenerateInsertCommand()).Returns("insert");
        generator.Setup(t => t.GenerateSearchQuery(It.IsAny<IReadOnlyCollection<FilterCriteria>>(), It.IsAny<IPage>(), It.IsAny<IReadOnlyList<SortCriteria>>())).Returns("search");
        generator.Setup(t => t.GenerateUpdateCommand()).Returns("update");
        generator.Setup(t => t.ParameterNaming).Returns(ParameterNaming.PropertyName);

        return generator.Object;
    }

    public record Meter : DomainEntityBase<Guid>, ICreationMoment, IRevisionMoment
    {
        public String Name { get; set; } = String.Empty;

        [NotMapped]
        public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

        [NotMapped]
        public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
