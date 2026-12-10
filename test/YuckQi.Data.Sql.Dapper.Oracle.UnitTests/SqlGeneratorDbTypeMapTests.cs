using System.Data;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;

namespace YuckQi.Data.Sql.Dapper.Oracle.UnitTests;

public class SqlGeneratorDbTypeMapTests
{
    private static readonly TestCaseData[] Mappings =
    [
        new TestCaseData(typeof(DateOnly), DbType.Date),
        new TestCaseData(typeof(Int16), DbType.Int16),
        new TestCaseData(typeof(Byte[]), DbType.Binary),
        new TestCaseData(typeof(SByte), DbType.Int16),
        new TestCaseData(typeof(UInt16), DbType.Int32),
        new TestCaseData(typeof(UInt32), DbType.Int64),
        new TestCaseData(typeof(UInt64), DbType.Decimal),
        new TestCaseData(typeof(Boolean), DbType.Int16),
        new TestCaseData(typeof(Guid), DbType.Binary),
        new TestCaseData(typeof(DateTime), DbType.DateTime),
        new TestCaseData(typeof(String), DbType.AnsiString)
    ];

    [TestCaseSource(nameof(Mappings))]
    public void DbTypeMap_MapsType(Type type, DbType expected)
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap[type], Is.EqualTo(expected));
    }

    [Test]
    public void DbTypeMap_DoesNotMapTimeOnly()
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap.ContainsKey(typeof(TimeOnly)), Is.False);
    }

    [Test]
    public void DbTypeMap_DoesNotUseDbTypesOdpNetCannotBind()
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap.Values, Has.None.EqualTo(DbType.Boolean).And.None.EqualTo(DbType.Guid).And.None.EqualTo(DbType.DateTime2));
    }
}
