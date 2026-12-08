using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using NUnit.Framework;
using YuckQi.Data.DocumentDb.DynamoDb.Filtering.Extensions;
using YuckQi.Data.Filtering;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests.Filtering.Extensions;

public class FilterCriteriaExtensionTests
{
    [Test]
    public void ToQueryFilter_WithBooleanValue_AddsNumberConditionLikeDefaultContext()
    {
        var parameters = new FilterCriteria[] { new("IsActive", true) };

        var condition = GetCondition(parameters.ToQueryFilter(), "IsActive");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.EQ));
            Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("1"));
            Assert.That(condition.AttributeValueList.Single().BOOL, Is.Null);
        });
    }

    [Test]
    public void ToQueryFilter_WithBooleanValueAndV2Conversion_AddsBoolCondition()
    {
        var parameters = new FilterCriteria[] { new("IsActive", true) };

        var condition = GetCondition(parameters.ToQueryFilter(DynamoDBEntryConversion.V2), "IsActive");

        Assert.Multiple(() =>
        {
            Assert.That(condition.AttributeValueList.Single().BOOL, Is.True);
            Assert.That(condition.AttributeValueList.Single().N, Is.Null);
        });
    }

    [Test]
    public void ToQueryFilter_WithContainsOperation_AddsContainsCondition()
    {
        var parameters = new FilterCriteria[] { new("Name", FilterOperation.Contains, "BC") };

        var condition = GetCondition(parameters.ToQueryFilter(), "Name");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.CONTAINS));
            Assert.That(condition.AttributeValueList.Single().S, Is.EqualTo("BC"));
        });
    }

    [Test]
    [SetCulture("de-DE")]
    public void ToQueryFilter_WithDecimalValue_AddsInvariantNumberCondition()
    {
        var parameters = new FilterCriteria[] { new("Price", 9.99m) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Price");

        Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("9.99"));
    }

    [Test]
    public void ToQueryFilter_WithDuplicateFieldName_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Age", FilterOperation.GreaterThan, 18), new("Age", FilterOperation.LessThan, 65) };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToQueryFilter();
    }

    [Test]
    public void ToQueryFilter_WithEmptyCollection_ReturnsEmptyFilter()
    {
        var parameters = Array.Empty<FilterCriteria>();

        var result = parameters.ToQueryFilter();

        Assert.That(result.ToConditions(), Is.Empty);
    }

    [Test]
    public void ToQueryFilter_WithEqualNullValue_AddsIsNullCondition()
    {
        var parameters = new FilterCriteria[] { new("Name", null) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Name");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.NULL));
            Assert.That(condition.AttributeValueList ?? [], Is.Empty);
        });
    }

    [Test]
    public void ToQueryFilter_WithGreaterThanNullValue_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Age", FilterOperation.GreaterThan, null) };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToQueryFilter();
    }

    [Test]
    public void ToQueryFilter_WithGuidValue_AddsStringCondition()
    {
        var tenant = Guid.NewGuid();
        var parameters = new FilterCriteria[] { new("TenantId", tenant) };

        var condition = GetCondition(parameters.ToQueryFilter(), "TenantId");

        Assert.That(condition.AttributeValueList.Single().S, Is.EqualTo(tenant.ToString()));
    }

    [Test]
    public void ToQueryFilter_WithInEmptyCollection_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Status", FilterOperation.In, Array.Empty<String>()) };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToQueryFilter();
    }

    [Test]
    public void ToQueryFilter_WithInOperation_AddsInConditionWithEveryValue()
    {
        var parameters = new FilterCriteria[] { new("Rank", FilterOperation.In, new[] { 1, 2, 3 }) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Rank");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.IN));
            Assert.That(condition.AttributeValueList.Select(t => t.N), Is.EqualTo(new[] { "1", "2", "3" }));
        });
    }

    [Test]
    public void ToQueryFilterAndToScanFilter_WithInBytes_ThrowArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Hash", FilterOperation.In, new Byte[] { 1, 2 }) };

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentException>(() => parameters.ToQueryFilter());
            Assert.Throws<ArgumentException>(() => parameters.ToScanFilter());
        }
    }

    [Test]
    public void ToQueryFilter_WithInScalarValue_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Status", FilterOperation.In, "Active") };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToQueryFilter();
    }

    [TestCase(FilterOperation.Equal, "EQ")]
    [TestCase(FilterOperation.GreaterThan, "GT")]
    [TestCase(FilterOperation.GreaterThanOrEqual, "GE")]
    [TestCase(FilterOperation.LessThan, "LT")]
    [TestCase(FilterOperation.LessThanOrEqual, "LE")]
    [TestCase(FilterOperation.NotEqual, "NE")]
    public void ToQueryFilter_WithOperation_AddsMatchingCondition(FilterOperation operation, String expected)
    {
        var parameters = new FilterCriteria[] { new("Age", operation, 18) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Age");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator.Value, Is.EqualTo(expected));
            Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("18"));
        });
    }

    [Test]
    public void ToQueryFilter_WithMultipleParameters_AddsEveryCondition()
    {
        var tenant = Guid.NewGuid();
        var parameters = new FilterCriteria[] { new("TenantId", tenant), new("Status", "Open") };

        var conditions = parameters.ToQueryFilter().ToConditions();

        Assert.Multiple(() =>
        {
            Assert.That(conditions["TenantId"].AttributeValueList.Single().S, Is.EqualTo(tenant.ToString()));
            Assert.That(conditions["Status"].AttributeValueList.Single().S, Is.EqualTo("Open"));
        });
    }

    [Test]
    public void ToQueryFilter_WithNotEqualNullValue_AddsIsNotNullCondition()
    {
        var parameters = new FilterCriteria[] { new("Name", FilterOperation.NotEqual, null) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Name");

        Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.NOT_NULL));
    }

    [TestCase((Byte) 1, "1")]
    [TestCase((SByte) (-1), "-1")]
    [TestCase((Int16) 7, "7")]
    [TestCase(42, "42")]
    [TestCase(100L, "100")]
    [TestCase((UInt16) 8080, "8080")]
    [TestCase((UInt32) 100, "100")]
    [TestCase((UInt64) 999, "999")]
    [TestCase(1.5f, "1.5")]
    [TestCase(3.14d, "3.14")]
    [SetCulture("de-DE")]
    public void ToQueryFilter_WithNumericValue_AddsInvariantNumberCondition(Object value, String expected)
    {
        var parameters = new FilterCriteria[] { new("Value", value) };

        var condition = GetCondition(parameters.ToQueryFilter(), "Value");

        Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo(expected));
    }

    [Test]
    public void ToQueryFilter_WithUnsupportedValueType_ThrowsNotSupportedException()
    {
        var parameters = new FilterCriteria[] { new("Data", new Object()) };

        Assert.Throws<NotSupportedException>(Act);

        return;

        void Act() => parameters.ToQueryFilter();
    }

    [Test]
    public void ToScanFilter_WithBooleanValue_AddsNumberConditionLikeDefaultContext()
    {
        var parameters = new FilterCriteria[] { new("IsActive", false) };

        var condition = GetCondition(parameters.ToScanFilter(), "IsActive");

        Assert.Multiple(() =>
        {
            Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("0"));
            Assert.That(condition.AttributeValueList.Single().S, Is.Null);
        });
    }

    [Test]
    public void ToScanFilter_WithBooleanValueAndV2Conversion_AddsBoolCondition()
    {
        var parameters = new FilterCriteria[] { new("IsActive", false) };

        var condition = GetCondition(parameters.ToScanFilter(DynamoDBEntryConversion.V2), "IsActive");

        Assert.Multiple(() =>
        {
            Assert.That(condition.AttributeValueList.Single().BOOL, Is.False);
            Assert.That(condition.AttributeValueList.Single().N, Is.Null);
        });
    }

    [Test]
    public void ToScanFilter_WithCharValue_AddsStringCondition()
    {
        var parameters = new FilterCriteria[] { new("Grade", 'A') };

        var condition = GetCondition(parameters.ToScanFilter(), "Grade");

        Assert.That(condition.AttributeValueList.Single().S, Is.EqualTo("A"));
    }

    [Test]
    public void ToScanFilter_WithContainsOperation_AddsContainsCondition()
    {
        var parameters = new FilterCriteria[] { new("Tags", FilterOperation.Contains, "red") };

        var condition = GetCondition(parameters.ToScanFilter(), "Tags");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.CONTAINS));
            Assert.That(condition.AttributeValueList.Single().S, Is.EqualTo("red"));
        });
    }

    [Test]
    [SetCulture("de-DE")]
    public void ToScanFilter_WithDecimalValue_AddsInvariantNumberCondition()
    {
        var parameters = new FilterCriteria[] { new("Price", 9.99m) };

        var condition = GetCondition(parameters.ToScanFilter(), "Price");

        Assert.Multiple(() =>
        {
            Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("9.99"));
            Assert.That(condition.AttributeValueList.Single().S, Is.Null);
        });
    }

    [Test]
    public void ToScanFilter_WithDuplicateFieldName_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Status", "Open"), new("Status", FilterOperation.NotEqual, "Closed") };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    [Test]
    public void ToScanFilter_WithEmptyCollection_ReturnsEmptyFilter()
    {
        var parameters = Array.Empty<FilterCriteria>();

        var result = parameters.ToScanFilter();

        Assert.That(result.ToConditions(), Is.Empty);
    }

    [Test]
    public void ToScanFilter_WithEnumValue_AddsCondition()
    {
        var parameters = new FilterCriteria[] { new("Day", DayOfWeek.Tuesday) };

        var condition = GetCondition(parameters.ToScanFilter(), "Day");

        Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("2"));
    }

    [Test]
    public void ToScanFilter_WithEqualNullValue_AddsIsNullCondition()
    {
        var parameters = new FilterCriteria[] { new("Name", null) };

        var condition = GetCondition(parameters.ToScanFilter(), "Name");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.NULL));
            Assert.That(condition.AttributeValueList ?? [], Is.Empty);
        });
    }

    [Test]
    public void ToScanFilter_WithGreaterThanNullValue_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Age", FilterOperation.GreaterThan, null) };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    [Test]
    public void ToScanFilter_WithInEmptyCollection_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Status", FilterOperation.In, new List<String>()) };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    [Test]
    public void ToScanFilter_WithInOperation_AddsInConditionWithEveryValue()
    {
        var parameters = new FilterCriteria[] { new("Status", FilterOperation.In, new List<String> { "Open", "Pending" }) };

        var condition = GetCondition(parameters.ToScanFilter(), "Status");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.IN));
            Assert.That(condition.AttributeValueList.Select(t => t.S), Is.EqualTo(new[] { "Open", "Pending" }));
        });
    }

    [Test]
    public void ToScanFilter_WithInScalarValue_ThrowsArgumentException()
    {
        var parameters = new FilterCriteria[] { new("Status", FilterOperation.In, "Active") };

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    [Test]
    public void ToScanFilter_WithInOperationAndV2Conversion_ConvertsEveryValue()
    {
        var parameters = new FilterCriteria[] { new("IsActive", FilterOperation.In, new[] { true, false }) };

        var condition = GetCondition(parameters.ToScanFilter(DynamoDBEntryConversion.V2), "IsActive");

        Assert.That(condition.AttributeValueList.Select(t => t.BOOL), Is.EqualTo(new Boolean?[] { true, false }));
    }

    [Test]
    public void ToScanFilter_WithInt32Value_AddsNumberCondition()
    {
        var parameters = new FilterCriteria[] { new("Id", 42) };

        var condition = GetCondition(parameters.ToScanFilter(), "Id");

        Assert.Multiple(() =>
        {
            Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo("42"));
            Assert.That(condition.AttributeValueList.Single().S, Is.Null);
        });
    }

    [Test]
    public void ToScanFilter_WithNotEqualNullValue_AddsIsNotNullCondition()
    {
        var parameters = new FilterCriteria[] { new("Name", FilterOperation.NotEqual, null) };

        var condition = GetCondition(parameters.ToScanFilter(), "Name");

        Assert.That(condition.ComparisonOperator, Is.EqualTo(ComparisonOperator.NOT_NULL));
    }

    [TestCase((Byte) 1, "1")]
    [TestCase((SByte) (-1), "-1")]
    [TestCase((Int16) 7, "7")]
    [TestCase(100L, "100")]
    [TestCase((UInt16) 8080, "8080")]
    [TestCase((UInt32) 100, "100")]
    [TestCase((UInt64) 999, "999")]
    [TestCase(1.5f, "1.5")]
    [TestCase(3.14d, "3.14")]
    [SetCulture("de-DE")]
    public void ToScanFilter_WithNumericValue_AddsInvariantNumberCondition(Object value, String expected)
    {
        var parameters = new FilterCriteria[] { new("Value", value) };

        var condition = GetCondition(parameters.ToScanFilter(), "Value");

        Assert.That(condition.AttributeValueList.Single().N, Is.EqualTo(expected));
    }

    [TestCase(FilterOperation.Contains, "CONTAINS")]
    [TestCase(FilterOperation.Equal, "EQ")]
    [TestCase(FilterOperation.GreaterThan, "GT")]
    [TestCase(FilterOperation.GreaterThanOrEqual, "GE")]
    [TestCase(FilterOperation.LessThan, "LT")]
    [TestCase(FilterOperation.LessThanOrEqual, "LE")]
    [TestCase(FilterOperation.NotEqual, "NE")]
    public void ToScanFilter_WithOperation_AddsMatchingCondition(FilterOperation operation, String expected)
    {
        var parameters = new FilterCriteria[] { new("Name", operation, "ABC") };

        var condition = GetCondition(parameters.ToScanFilter(), "Name");

        Assert.Multiple(() =>
        {
            Assert.That(condition.ComparisonOperator.Value, Is.EqualTo(expected));
            Assert.That(condition.AttributeValueList.Single().S, Is.EqualTo("ABC"));
        });
    }

    [Test]
    public void ToScanFilter_WithUnknownOperation_ThrowsArgumentOutOfRangeException()
    {
        var parameters = new FilterCriteria[] { new("Name", FilterOperation.Unknown, "ABC") };

        Assert.Throws<ArgumentOutOfRangeException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    [Test]
    public void ToScanFilter_WithUnsupportedValueType_ThrowsNotSupportedException()
    {
        var parameters = new FilterCriteria[] { new("Data", new Object()) };

        Assert.Throws<NotSupportedException>(Act);

        return;

        void Act() => parameters.ToScanFilter();
    }

    private static Condition GetCondition(Filter filter, String attributeName)
    {
        return filter.ToConditions()[attributeName];
    }
}
