using System.Data.Common;
using System.Data;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.PostgreSql.UnitTests.Handlers.Read;

public class FilterBindingTests
{
    [Test]
    public void Get_WithDateOnlyFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("BornOn", new DateOnly(2024, 2, 29)) };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.Date));
            Assert.That(bound.Single().Value, Is.EqualTo(new DateTime(2024, 2, 29)));
        });
    }

    [Test]
    public void Get_WithTimeOnlyFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("OpensAt", new TimeOnly(9, 30)) };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.Time));
            Assert.That(bound.Single().Value, Is.EqualTo(new TimeSpan(9, 30, 0)));
        });
    }

    [Table("Bound")]
    public record BoundEntity : DomainEntityBase<Int32>
    {
        public DateOnly BornOn { get; set; }

        public TimeOnly OpensAt { get; set; }
    }
}
