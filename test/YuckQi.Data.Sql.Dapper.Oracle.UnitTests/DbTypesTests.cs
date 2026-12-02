using System.Data;
using NUnit.Framework;

namespace YuckQi.Data.Sql.Dapper.Oracle.UnitTests;

public class DbTypesTests
{
    private static readonly TestCaseData[] Mappings =
    [
        new TestCaseData(typeof(DateOnly), DbType.Date),
        new TestCaseData(typeof(Int16), DbType.Int16),
        new TestCaseData(typeof(Byte[]), DbType.Binary),
        new TestCaseData(typeof(Boolean), DbType.Int16),
        new TestCaseData(typeof(Guid), DbType.Binary),
        new TestCaseData(typeof(DateTime), DbType.DateTime),
        new TestCaseData(typeof(String), DbType.AnsiString)
    ];

    [TestCaseSource(nameof(Mappings))]
    public void Default_MapsType(Type type, DbType expected)
    {
        Assert.That(DbTypes.Default[type], Is.EqualTo(expected));
    }

    [Test]
    public void Default_DoesNotMapTimeOnly()
    {
        Assert.That(DbTypes.Default.ContainsKey(typeof(TimeOnly)), Is.False);
    }

    [Test]
    public void Default_DoesNotUseDbTypesOdpNetCannotBind()
    {
        Assert.That(DbTypes.Default.Values, Has.None.EqualTo(DbType.Boolean).And.None.EqualTo(DbType.Guid).And.None.EqualTo(DbType.DateTime2));
    }
}
