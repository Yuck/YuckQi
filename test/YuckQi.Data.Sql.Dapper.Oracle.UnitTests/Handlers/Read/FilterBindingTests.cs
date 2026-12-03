using System.Data.Common;
using System.Data;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.Oracle.UnitTests.Handlers.Read;

public class FilterBindingTests
{
    [Test]
    public void Get_WithBooleanFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("Active", true) };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.Int16));
            Assert.That(bound.Single().Value, Is.EqualTo((Int16) 1));
        });
    }

    [Test]
    public void Get_WithDateTimeFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("UpdatedAt", new DateTime(2024, 2, 29, 13, 45, 0)) };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.DateTime));
            Assert.That(bound.Single().Value, Is.EqualTo(new DateTime(2024, 2, 29, 13, 45, 0)));
        });
    }

    [Test]
    public void Get_WithGuidFilter_BindsDefaultDbType()
    {
        var bound = new List<DbParameter>();
        var handler = new RetrievalHandler<BoundEntity, Int32, IDbTransaction>(new SqlGenerator<BoundEntity>());
        var parameters = new[] { new FilterCriteria("ExternalId", Guid.Parse("00112233-4455-6677-8899-aabbccddeeff")) };

        handler.Get(parameters, MockDbFactory.CreateTransaction(boundParameters: bound));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Single().DbType, Is.EqualTo(DbType.Binary));
            Assert.That(bound.Single().Value, Is.EqualTo(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff").ToByteArray()));
        });
    }

    [Table("Bound")]
    public record BoundEntity : DomainEntityBase<Int32>
    {
        public Boolean Active { get; set; }

        public DateTime UpdatedAt { get; set; }

        public Guid ExternalId { get; set; }
    }
}
