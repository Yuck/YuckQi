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
        new TestCaseData(typeof(SByte), DbType.Int16),
        new TestCaseData(typeof(UInt16), DbType.Int32),
        new TestCaseData(typeof(UInt32), DbType.Int64),
        new TestCaseData(typeof(UInt64), DbType.Int64),
        new TestCaseData(typeof(TimeOnly), DbType.Time)
    ];

    [TestCaseSource(nameof(Mappings))]
    public void DbTypeMap_MapsType(Type type, DbType expected)
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap[type], Is.EqualTo(expected));
    }

    [Test]
    public void DbTypeMap_ConvertsOffsetsToUtc()
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap.ConvertsOffsetsToUtc, Is.True);
    }

    [Test]
    public void DbTypeMap_LeavesDateTimeToProvider()
    {
        Assert.That(new SqlGenerator<OrderRecord>().DbTypeMap.ContainsKey(typeof(DateTime)), Is.False);
    }
}
