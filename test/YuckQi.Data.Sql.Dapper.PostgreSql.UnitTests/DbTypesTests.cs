using System.Data;
using NUnit.Framework;

namespace YuckQi.Data.Sql.Dapper.PostgreSql.UnitTests;

public class DbTypesTests
{
    private static readonly TestCaseData[] Mappings =
    [
        new TestCaseData(typeof(DateOnly), DbType.Date),
        new TestCaseData(typeof(Int16), DbType.Int16),
        new TestCaseData(typeof(Byte[]), DbType.Binary),
        new TestCaseData(typeof(TimeOnly), DbType.Time)
    ];

    [TestCaseSource(nameof(Mappings))]
    public void Default_MapsType(Type type, DbType expected)
    {
        Assert.That(DbTypes.Default[type], Is.EqualTo(expected));
    }
}
