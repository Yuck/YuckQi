using System.Data;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;

namespace YuckQi.Data.Sql.Dapper.PostgreSql.UnitTests;

public class SqlGeneratorDbTypeMapTests
{
    private static readonly TestCaseData[] Mappings =
    [
        new TestCaseData(typeof(DateOnly), DbType.Date),
        new TestCaseData(typeof(Int16), DbType.Int16),
        new TestCaseData(typeof(Byte[]), DbType.Binary),
        new TestCaseData(typeof(TimeOnly), DbType.Time)
    ];

    [TestCaseSource(nameof(Mappings))]
    public void DbTypeMap_MapsType(Type type, DbType expected)
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap[type], Is.EqualTo(expected));
    }
}
