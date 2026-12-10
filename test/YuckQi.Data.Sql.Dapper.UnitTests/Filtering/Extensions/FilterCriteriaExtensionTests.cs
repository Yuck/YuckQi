using System.Data;
using System.Data.Common;
using Dapper;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.Dapper.Filtering;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Filtering.Extensions;

public class FilterCriteriaExtensionTests
{
    [Test]
    public void FilterCriteria_SingleValue_IsValid()
    {
        var criteria = new[] { new FilterCriteria("thing", "a test") };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(1));
            Assert.That(parameters.ParameterNames.First(), Is.EqualTo("p0"));
            Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("a test"));
        });
    }

    [Test]
    public void FilterCriteria_NullValue_IsNotBoundAndKeepsPosition()
    {
        var criteria = new[] { new FilterCriteria("thing", null), new FilterCriteria("age", FilterOperation.NotEqual, null), new FilterCriteria("size", FilterOperation.GreaterThan, null), new FilterCriteria("other", 1) };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "p3" }));
    }

    [Test]
    [SetCulture("sv-SE")]
    public void FilterCriteria_ContainsOperation_FormatsValueInvariantly()
    {
        var criteria = new[] { new FilterCriteria("price", FilterOperation.Contains, -1.5m) };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("%-1.5%"));
    }

    [Test]
    public void FilterCriteria_EmptyList_IsValid()
    {
        var parameters = new List<FilterCriteria>().ToDynamicParameters();

        Assert.That(parameters.ParameterNames.Count(), Is.Zero);
    }

    [Test]
    public void FilterCriteria_MultipleValues_IsValid()
    {
        var criteria = new[] { new FilterCriteria("thing", "a test"), new FilterCriteria("other", 1234.56M) };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(2));
            Assert.That(parameters.ParameterNames.First(), Is.EqualTo("p0"));
            Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("a test"));
            Assert.That(parameters.ParameterNames.Last(), Is.EqualTo("p1"));
            Assert.That(parameters.Get<Object>("p1"), Is.EqualTo(1234.56M));
        });
    }

    [Test]
    public void FilterCriteria_NullParameters_ReturnsEmptyParameters()
    {
        var parameters = ((IEnumerable<FilterCriteria>?) null).ToDynamicParameters();

        Assert.That(parameters.ParameterNames.Count(), Is.Zero);
    }

    [Test]
    public void FilterCriteria_ContainsOperation_WrapsValueAsSubstringPattern()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.Contains, "Guy") };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(1));
            Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("%Guy%"));
        });
    }

    [Test]
    public void FilterCriteria_ContainsOperation_EscapesWildcardsAndEscapeCharacter()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.Contains, @"100%_off\") };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.Get<Object>("p0"), Is.EqualTo(@"%100\%\_off\\%"));
    }

    [Test]
    public void FilterCriteria_ContainsOperation_DoesNotEscapeOpeningBracket()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.Contains, "A[B-C]") };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("%A[B-C]%"));
    }

    [Test]
    public void FilterCriteria_ContainsOperation_WithNullValue_ThrowsArgumentException()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.Contains, null) };

        Assert.Throws<ArgumentException>(() => criteria.ToDynamicParameters());
    }

    [Test]
    public void FilterCriteria_InOperation_IsValid()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.In, new[] { 10, 20, 30 }) };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(3));
            Assert.That(parameters.Get<Object>("p0_0"), Is.EqualTo(10));
            Assert.That(parameters.Get<Object>("p0_1"), Is.EqualTo(20));
            Assert.That(parameters.Get<Object>("p0_2"), Is.EqualTo(30));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_WithNonEnumerableValue_ThrowsArgumentException()
    {
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.In, 42) };

        Assert.Throws<ArgumentException>(() => criteria.ToDynamicParameters());
    }

    [Test]
    public void FilterCriteria_WithDbTypeMap_IsValid()
    {
        var dbTypeMap = new Dictionary<Type, DbType> { { typeof(String), DbType.AnsiString } };
        var criteria = new[] { new FilterCriteria("thing", "a test") };
        var parameters = criteria.ToDynamicParameters(dbTypeMap);

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(1));
            Assert.That(parameters.Get<Object>("p0"), Is.EqualTo("a test"));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_WithDbTypeMap_IsValid()
    {
        var dbTypeMap = new Dictionary<Type, DbType> { { typeof(Int32), DbType.Int32 } };
        var criteria = new[] { new FilterCriteria("thing", FilterOperation.In, new[] { 10, 20 }) };
        var parameters = criteria.ToDynamicParameters(dbTypeMap);

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames.Count(), Is.EqualTo(2));
            Assert.That(parameters.Get<Object>("p0_0"), Is.EqualTo(10));
            Assert.That(parameters.Get<Object>("p0_1"), Is.EqualTo(20));
        });
    }

    [Test]
    public void FilterCriteria_WithNullValueAndDbTypeMap_IsValid()
    {
        var dbTypeMap = new Dictionary<Type, DbType> { { typeof(String), DbType.AnsiString } };
        var criteria = new[] { new FilterCriteria("thing", null) };
        var parameters = criteria.ToDynamicParameters(dbTypeMap);

        Assert.That(parameters.ParameterNames, Is.Empty);
    }

    [Test]
    public void FilterCriteria_MultipleCriteriaOnSameField_BindEachValue()
    {
        var criteria = new[] { new FilterCriteria("Age", FilterOperation.GreaterThanOrEqual, 18), new FilterCriteria("Age", FilterOperation.LessThanOrEqual, 65) };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "p0", "p1" }));
            Assert.That(parameters.Get<Object>("p0"), Is.EqualTo(18));
            Assert.That(parameters.Get<Object>("p1"), Is.EqualTo(65));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_DoesNotCollideWithOtherFieldNames()
    {
        var criteria = new[] { new FilterCriteria("Address", FilterOperation.In, new[] { "a", "b" }), new FilterCriteria("Address1", "c") };
        var parameters = criteria.ToDynamicParameters();

        Assert.Multiple(() =>
        {
            Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "p0_0", "p0_1", "p1" }));
            Assert.That(parameters.Get<Object>("p0_1"), Is.EqualTo("b"));
            Assert.That(parameters.Get<Object>("p1"), Is.EqualTo("c"));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_WithStringValue_ThrowsArgumentException()
    {
        var criteria = new[] { new FilterCriteria("Code", FilterOperation.In, "ABC") };

        Assert.Throws<ArgumentException>(() => criteria.ToDynamicParameters());
    }

    [Test]
    public void FilterCriteria_InOperation_WithByteArrayValue_ThrowsArgumentException()
    {
        var criteria = new[] { new FilterCriteria("Code", FilterOperation.In, new Byte[] { 1, 2, 3 }) };

        Assert.Throws<ArgumentException>(() => criteria.ToDynamicParameters());
    }

    [Test]
    public void FilterCriteria_InOperation_WithNullValue_ThrowsArgumentException()
    {
        var criteria = new[] { new FilterCriteria("Code", FilterOperation.In, null) };

        Assert.Throws<ArgumentException>(() => criteria.ToDynamicParameters());
    }

    [Test]
    public void FilterCriteria_InOperation_WithNullElement_SkipsNullAndKeepsElementPositions()
    {
        var criteria = new[] { new FilterCriteria("Code", FilterOperation.In, new String?[] { null, "a", null, "b" }) };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "p0_1", "p0_3" }));
    }

    [Test]
    public void FilterCriteria_InOperation_WithOnlyNullElements_BindsNothing()
    {
        var criteria = new[] { new FilterCriteria("Code", FilterOperation.In, new String?[] { null }), new FilterCriteria("Name", "x") };
        var parameters = criteria.ToDynamicParameters();

        Assert.That(parameters.ParameterNames, Is.EqualTo(new[] { "p1" }));
    }

    [Test]
    public void FilterCriteria_WithMappedType_BindsMappedDbType()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(String), DbType.String } });
        var bound = Bind(new[] { new FilterCriteria("Name", "東京") }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.String));
            Assert.That(bound[0].Value, Is.EqualTo("東京"));
        });
    }

    [Test]
    public void FilterCriteria_WithBooleanMappedToInt16_BindsOneOrZero()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Boolean), DbType.Int16 } });
        var bound = Bind(new[] { new FilterCriteria("Active", true), new FilterCriteria("Deleted", false) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Select(t => t.DbType), Is.EqualTo(new[] { DbType.Int16, DbType.Int16 }));
            Assert.That(bound.Select(t => t.Value), Is.EqualTo(new Object[] { (Int16) 1, (Int16) 0 }));
        });
    }

    [TestCase(DbType.Byte, (Byte) 1)]
    [TestCase(DbType.Int32, 1)]
    [TestCase(DbType.Int64, 1L)]
    [TestCase(DbType.Decimal, 1D)]
    public void FilterCriteria_WithBooleanMappedToNumber_BindsOneOfThatType(DbType dbType, Object expected)
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Boolean), dbType } });
        var bound = Bind(new[] { new FilterCriteria("Active", true) }.ToDynamicParameters(map));
        var value = dbType == DbType.Decimal ? Convert.ToDecimal(expected) : expected;

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(dbType));
            Assert.That(bound[0].Value, Is.EqualTo(value));
            Assert.That(bound[0].Value?.GetType(), Is.EqualTo(value.GetType()));
        });
    }

    [Test]
    public void FilterCriteria_WithBooleanMappedToBoolean_BindsBoolean()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Boolean), DbType.Boolean } });
        var bound = Bind(new[] { new FilterCriteria("Active", true) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Boolean));
            Assert.That(bound[0].Value, Is.EqualTo(true));
        });
    }

    [Test]
    public void FilterCriteria_WithDateOnlyMappedToDate_BindsMidnightDateTime()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(DateOnly), DbType.Date } });
        var bound = Bind(new[] { new FilterCriteria("BornOn", new DateOnly(2024, 2, 29)) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Date));
            Assert.That(bound[0].Value, Is.EqualTo(new DateTime(2024, 2, 29)));
        });
    }

    [Test]
    public void FilterCriteria_WithTimeOnlyMappedToTime_BindsTimeSpan()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(TimeOnly), DbType.Time } });
        var bound = Bind(new[] { new FilterCriteria("OpensAt", new TimeOnly(9, 30, 15)) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Time));
            Assert.That(bound[0].Value, Is.EqualTo(new TimeSpan(9, 30, 15)));
        });
    }

    [Test]
    public void FilterCriteria_WithGuidMappedToBinary_BindsGuidBytes()
    {
        var guid = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Guid), DbType.Binary } });
        var bound = Bind(new[] { new FilterCriteria("Id", guid) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Binary));
            Assert.That(bound[0].Value, Is.EqualTo(guid.ToByteArray()));
        });
    }

    [Test]
    public void FilterCriteria_WithGuidMappedToGuid_BindsGuid()
    {
        var guid = Guid.NewGuid();
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Guid), DbType.Guid } });
        var bound = Bind(new[] { new FilterCriteria("Id", guid) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Guid));
            Assert.That(bound[0].Value, Is.EqualTo(guid));
        });
    }

    [Test]
    public void FilterCriteria_WithByteArrayMappedToBinary_BindsBytes()
    {
        var bytes = new Byte[] { 1, 2, 3 };
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(Byte[]), DbType.Binary } });
        var bound = Bind(new[] { new FilterCriteria("Hash", bytes) }.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.Binary));
            Assert.That(bound[0].Value, Is.EqualTo(bytes));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_WithMappedType_ConvertsEachElement()
    {
        var map = new DbTypeMap(new Dictionary<Type, DbType> { { typeof(DateOnly), DbType.Date } });
        var criteria = new[] { new FilterCriteria("BornOn", FilterOperation.In, new DateOnly?[] { new DateOnly(2024, 1, 1), null, new DateOnly(2024, 12, 31) }) };
        var bound = Bind(criteria.ToDynamicParameters(map));

        Assert.Multiple(() =>
        {
            Assert.That(bound.Select(t => t.ParameterName), Is.EqualTo(new[] { "p0_0", "p0_2" }));
            Assert.That(bound.Select(t => t.Value), Is.EqualTo(new Object[] { new DateTime(2024, 1, 1), new DateTime(2024, 12, 31) }));
        });
    }

    [Test]
    public void FilterCriteria_InOperation_WithinParameterLimit_BindsEachElement()
    {
        var bound = Bind(new[] { new FilterCriteria("Id", FilterOperation.In, new[] { 1, 2 }) }.ToDynamicParameters(null, 2));

        Assert.That(bound.Select(t => t.ParameterName), Is.EqualTo(new[] { "p0_0", "p0_1" }));
    }

    [Test]
    public void FilterCriteria_InOperation_OverParameterLimit_BindsJsonArrayWithoutNulls()
    {
        var bound = Bind(new[] { new FilterCriteria("Id", FilterOperation.In, new Int32?[] { 1, null, 2, 3 }) }.ToDynamicParameters(null, 2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound.Select(t => t.ParameterName), Is.EqualTo(new[] { "p0" }));
            Assert.That(bound[0].DbType, Is.EqualTo(DbType.String));
            Assert.That(bound[0].Value, Is.EqualTo("[1,2,3]"));
        }
    }

    [Test]
    public void FilterCriteria_InOperation_WithEnumsOverParameterLimit_BindsUnderlyingValues()
    {
        var bound = Bind(new[] { new FilterCriteria("Day", FilterOperation.In, new[] { DayOfWeek.Monday, DayOfWeek.Friday }) }.ToDynamicParameters(null, 1));

        Assert.That(bound[0].Value, Is.EqualTo("[1,5]"));
    }

    [Test]
    public void FilterCriteria_InOperation_WithOtherTypesOverParameterLimit_BindsEachElement()
    {
        var bound = Bind(new[] { new FilterCriteria("Price", FilterOperation.In, new[] { 1.5m, 2.5m }) }.ToDynamicParameters(null, 1));

        Assert.That(bound.Select(t => t.ParameterName), Is.EqualTo(new[] { "p0_0", "p0_1" }));
    }

    private static List<DbParameter> Bind(DynamicParameters parameters)
    {
        var bound = new List<DbParameter>();

        MockDbFactory.CreateConnection(boundParameters: bound).Execute("select 1", parameters);

        return bound;
    }
}
