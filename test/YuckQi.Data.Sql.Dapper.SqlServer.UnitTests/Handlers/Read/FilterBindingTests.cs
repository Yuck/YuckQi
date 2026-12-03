using System.Data.Common;
using System.Data;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.SqlServer.UnitTests.Handlers.Read;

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
    public void Get_WithStringFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("Name", "\u6771\u4eac") };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.String));
            Assert.That(bound.Single().Value, Is.EqualTo("\u6771\u4eac"));
        });
    }

    [Table("Bound")]
    public record BoundEntity : DomainEntityBase<Int32>
    {
        public DateOnly BornOn { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
