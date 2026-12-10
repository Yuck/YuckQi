using System.Data;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Filtering;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Filtering;

public class DbTypeMapTests
{
    [Test]
    public void Constructor_CopiesEntries()
    {
        var source = new Dictionary<Type, DbType> { { typeof(String), DbType.AnsiString } };
        var map = new DbTypeMap(source);

        source[typeof(String)] = DbType.String;

        Assert.That(map[typeof(String)], Is.EqualTo(DbType.AnsiString));
    }

    [Test]
    public void With_ExistingType_ReplacesEntryInNewMap()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(String), DbType.String }, { typeof(Int32), DbType.Int32 } });
        var ansi = map.With(typeof(String), DbType.AnsiString);

        Assert.Multiple(() =>
        {
            Assert.That(ansi[typeof(String)], Is.EqualTo(DbType.AnsiString));
            Assert.That(ansi[typeof(Int32)], Is.EqualTo(DbType.Int32));
            Assert.That(map[typeof(String)], Is.EqualTo(DbType.String));
        });
    }

    [Test]
    public void With_NewType_AddsEntry()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType>()).With(typeof(TimeOnly), DbType.Time);

        Assert.That(map[typeof(TimeOnly)], Is.EqualTo(DbType.Time));
    }

    [Test]
    public void Constructor_WithMapThatConvertsOffsets_KeepsConvertingOffsets()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType>()) { ConvertsOffsetsToUtc = true };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(new DbTypeMap(map).ConvertsOffsetsToUtc, Is.True);
            Assert.That(map.With(typeof(String), DbType.String).ConvertsOffsetsToUtc, Is.True);
            Assert.That(new DbTypeMap(new Dictionary<Type, DbType>()).ConvertsOffsetsToUtc, Is.False);
        }
    }
}
