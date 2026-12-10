using System.Data;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Handlers.Read;
using YuckQi.Data.Sql.Dapper.Handlers.Write;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Handlers;

public class NullSqlGeneratorTests
{
    private static readonly IReadOnlyDictionary<Type, DbType> DbTypeMap = new Dictionary<Type, DbType>();

    [Test]
    public void Constructors_WithNullSqlGenerator_ThrowArgumentNullException()
    {
        using (Assert.EnterMultipleScope())
        {
            AssertThrows(() => new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(null!, DbTypeMap));
            AssertThrows(() => new PhysicalDeletionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(null!, DbTypeMap));
            AssertThrows(() => new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(null!, DbTypeMap));
            AssertThrows(() => new RevisionHandler<Order, OrderKey, IDbTransaction, OrderRecord>(null!, DbTypeMap));
            AssertThrows(() => new SearchHandler<Order, OrderKey, IDbTransaction, OrderRecord>(null!, DbTypeMap));
        }
    }

    private static void AssertThrows(Func<Object> construct)
    {
        var exception = Assert.Throws<ArgumentNullException>(() => construct());

        Assert.That(exception?.ParamName, Is.EqualTo("sqlGenerator"));
    }
}
