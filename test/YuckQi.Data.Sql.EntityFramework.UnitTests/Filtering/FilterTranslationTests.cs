using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sql.EntityFramework.Handlers.Read;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests.Filtering;

public class FilterTranslationTests
{
    private static readonly Guid FirstCode = Guid.Parse("8c1f5a4e-2d3b-4c6a-9e7f-0a1b2c3d4e5f");

    private static readonly Guid SecondCode = Guid.Parse("1d2e3f40-5a6b-4c7d-8e9f-a0b1c2d3e4f5");

    [Test]
    public void Contains_WithDifferentValues_CompilesQueryOnce()
    {
        var recorder = new QueryExpressionRecorder();
        using var context = CreateContext(nameof(Contains_WithDifferentValues_CompilesQueryOnce), recorder);

        var first = GetIds(context, new FilterCriteria("Url", FilterOperation.Contains, "first"));
        var second = GetIds(context, new FilterCriteria("Url", FilterOperation.Contains, "second"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(new[] { 1 }));
            Assert.That(second, Is.EqualTo(new[] { 2 }));
            Assert.That(recorder.Expressions, Has.Count.EqualTo(1));
            Assert.That(recorder.Expressions.Single().ToString(), Does.Not.Contain("first"));
        }
    }

    [Test]
    public void Equal_WithDifferentValues_CompilesQueryOnce()
    {
        var recorder = new QueryExpressionRecorder();
        using var context = CreateContext(nameof(Equal_WithDifferentValues_CompilesQueryOnce), recorder);

        var first = GetIds(context, new FilterCriteria("Url", "https://first.example"));
        var second = GetIds(context, new FilterCriteria("Url", "https://second.example"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(new[] { 1 }));
            Assert.That(second, Is.EqualTo(new[] { 2 }));
            Assert.That(recorder.Expressions, Has.Count.EqualTo(1));
            Assert.That(recorder.Expressions.Single().ToString(), Does.Not.Contain("first.example"));
        }
    }

    [Test]
    public void Equal_WithDoubleForInt32WithFraction_ThrowsArgumentException()
    {
        using var context = CreateContext(nameof(Equal_WithDoubleForInt32WithFraction_ThrowsArgumentException));

        Assert.Throws<ArgumentException>(() => GetIds(context, new FilterCriteria("Id", 1.5)));
    }

    [Test]
    public void Equal_WithEnumStoredAsString_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithEnumStoredAsString_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("ReportedState", "Delivered"));

        Assert.That(ids, Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Equal_WithInt32ForEnum_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithInt32ForEnum_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("State", 2));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithInt64ForInt32_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithInt64ForInt32_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("Id", 2L));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithInt64ForNullableInt32_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithInt64ForNullableInt32_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("Priority", 5L));

        Assert.That(ids, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Equal_WithNullForNonNullableProperty_ReturnsNothing()
    {
        using var context = CreateContext(nameof(Equal_WithNullForNonNullableProperty_ReturnsNothing));

        var ids = GetIds(context, new FilterCriteria("Id", null));

        Assert.That(ids, Is.Empty);
    }

    [Test]
    public void Equal_WithNullForNullableProperty_ReturnsNullMatches()
    {
        using var context = CreateContext(nameof(Equal_WithNullForNullableProperty_ReturnsNullMatches));

        var ids = GetIds(context, new FilterCriteria("Priority", null));

        Assert.That(ids, Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Equal_WithStringForDateOnly_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithStringForDateOnly_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("DispatchDay", "2026-02-01"));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithStringForEnum_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithStringForEnum_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("State", "delivered"));

        Assert.That(ids, Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Equal_WithStringForGuid_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithStringForGuid_ReturnsMatch));

        var ids = GetIds(context, new FilterCriteria("TrackingCode", SecondCode.ToString()));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithUnparsableString_ThrowsArgumentException()
    {
        using var context = CreateContext(nameof(Equal_WithUnparsableString_ThrowsArgumentException));

        Assert.Throws<ArgumentException>(() => GetIds(context, new FilterCriteria("TrackingCode", "not-a-guid")));
    }

    [Test]
    public void FieldName_WithDifferentCase_ResolvesSingleCandidate()
    {
        using var context = CreateContext(nameof(FieldName_WithDifferentCase_ResolvesSingleCandidate));

        var ids = GetIds(context, new FilterCriteria("trackingcode", FirstCode));

        Assert.That(ids, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void FieldName_WithExactCase_PrefersExactMatch()
    {
        using var context = CreateContext(nameof(FieldName_WithExactCase_PrefersExactMatch));

        var lower = GetIds(context, new FilterCriteria("Url", "https://first.example"));
        var upper = GetIds(context, new FilterCriteria("URL", "HTTPS://FIRST.EXAMPLE"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lower, Is.EqualTo(new[] { 1 }));
            Assert.That(upper, Is.EqualTo(new[] { 1 }));
        }
    }

    [Test]
    public void FieldName_WithSeveralCaseInsensitiveMatches_ThrowsInvalidOperationException()
    {
        using var context = CreateContext(nameof(FieldName_WithSeveralCaseInsensitiveMatches_ThrowsInvalidOperationException));

        Assert.Throws<InvalidOperationException>(() => GetIds(context, new FilterCriteria("url", "https://first.example")));
    }

    [Test]
    public void FieldName_WithUnknownProperty_ThrowsInvalidOperationException()
    {
        using var context = CreateContext(nameof(FieldName_WithUnknownProperty_ThrowsInvalidOperationException));

        Assert.Throws<InvalidOperationException>(() => GetIds(context, new FilterCriteria("Missing", 1)));
    }

    [Test]
    public void GreaterThan_WithEnumStoredAsString_ThrowsNotSupportedException()
    {
        using var context = CreateContext(nameof(GreaterThan_WithEnumStoredAsString_ThrowsNotSupportedException));

        Assert.Throws<NotSupportedException>(() => GetIds(context, new FilterCriteria("ReportedState", FilterOperation.GreaterThan, ShipmentState.Pending)));
    }

    [Test]
    public void GreaterThan_WithInt32ForEnum_ReturnsMatches()
    {
        using var context = CreateContext(nameof(GreaterThan_WithInt32ForEnum_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("State", FilterOperation.GreaterThan, 1));

        Assert.That(ids, Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void GreaterThanOrEqual_WithEnumForNullableEnum_ReturnsMatches()
    {
        using var context = CreateContext(nameof(GreaterThanOrEqual_WithEnumForNullableEnum_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("PreviousState", FilterOperation.GreaterThanOrEqual, ShipmentState.Shipped));

        Assert.That(ids, Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void In_WithDifferentValues_CompilesQueryOnce()
    {
        var recorder = new QueryExpressionRecorder();
        using var context = CreateContext(nameof(In_WithDifferentValues_CompilesQueryOnce), recorder);

        var first = GetIds(context, new FilterCriteria("Id", FilterOperation.In, new[] { 1, 2 }));
        var second = GetIds(context, new FilterCriteria("Id", FilterOperation.In, new[] { 3 }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(second, Is.EqualTo(new[] { 3 }));
            Assert.That(recorder.Expressions, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public void In_WithEnumStoredAsString_ReturnsMatches()
    {
        using var context = CreateContext(nameof(In_WithEnumStoredAsString_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("ReportedState", FilterOperation.In, new[] { 2, 3 }));

        Assert.That(ids, Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void In_WithInt32ValuesForEnum_ReturnsMatches()
    {
        using var context = CreateContext(nameof(In_WithInt32ValuesForEnum_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("State", FilterOperation.In, new[] { 1, 3 }));

        Assert.That(ids, Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void In_WithInt64ValuesForInt32_ReturnsMatches()
    {
        using var context = CreateContext(nameof(In_WithInt64ValuesForInt32_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("Id", FilterOperation.In, new List<Int64> { 1, 3 }));

        Assert.That(ids, Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void In_WithNullMemberForNonNullableProperty_IgnoresNull()
    {
        using var context = CreateContext(nameof(In_WithNullMemberForNonNullableProperty_IgnoresNull));

        var ids = GetIds(context, new FilterCriteria("Id", FilterOperation.In, new Object?[] { 2, null }));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void In_WithNullMemberForNullableEnum_ReturnsNullMatches()
    {
        using var context = CreateContext(nameof(In_WithNullMemberForNullableEnum_ReturnsNullMatches));

        var ids = GetIds(context, new FilterCriteria("PreviousState", FilterOperation.In, new Object?[] { ShipmentState.Pending, null }));

        Assert.That(ids, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void In_WithNullMemberForNullableInt32_ReturnsNullMatches()
    {
        using var context = CreateContext(nameof(In_WithNullMemberForNullableInt32_ReturnsNullMatches));

        var ids = GetIds(context, new FilterCriteria("Priority", FilterOperation.In, new Object?[] { 5, null }));

        Assert.That(ids, Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void In_WithStringForGuid_TreatsStringAsSingleValue()
    {
        using var context = CreateContext(nameof(In_WithStringForGuid_TreatsStringAsSingleValue));

        var ids = GetIds(context, new FilterCriteria("TrackingCode", FilterOperation.In, FirstCode.ToString()));

        Assert.That(ids, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void In_WithStringForString_TreatsStringAsSingleValue()
    {
        using var context = CreateContext(nameof(In_WithStringForString_TreatsStringAsSingleValue));

        var ids = GetIds(context, new FilterCriteria("Url", FilterOperation.In, "https://second.example"));

        Assert.That(ids, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void In_WithStringValuesForEnum_ReturnsMatches()
    {
        using var context = CreateContext(nameof(In_WithStringValuesForEnum_ReturnsMatches));

        var ids = GetIds(context, new FilterCriteria("State", FilterOperation.In, new[] { "Pending", "Shipped" }));

        Assert.That(ids, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    [SetCulture("de-DE")]
    public void Contains_WithDecimalUnderOtherCulture_FormatsValueInvariantly()
    {
        using var context = CreateContext(nameof(Contains_WithDecimalUnderOtherCulture_FormatsValueInvariantly));

        context.Shipments.Add(new ShipmentRecord { Id = 4, Url = "https://example/v1.5" });
        context.SaveChanges();

        Assert.That(GetIds(context, new FilterCriteria("Url", FilterOperation.Contains, 1.5m)), Is.EqualTo(new[] { 4 }));
    }

    [TestCase(FilterOperation.GreaterThan, new[] { 3 })]
    [TestCase(FilterOperation.GreaterThanOrEqual, new[] { 2, 3 })]
    [TestCase(FilterOperation.LessThan, new[] { 1 })]
    [TestCase(FilterOperation.LessThanOrEqual, new[] { 1, 2 })]
    public void Range_WithString_ComparesText(FilterOperation operation, Int32[] expected)
    {
        using var context = CreateContext($"{nameof(Range_WithString_ComparesText)}_{operation}");

        Assert.That(GetIds(context, new FilterCriteria("Url", operation, "https://second.example")), Is.EqualTo(expected));
    }

    [Test]
    public void Range_WithNullForString_ReturnsNothing()
    {
        using var context = CreateContext(nameof(Range_WithNullForString_ReturnsNothing));

        Assert.That(GetIds(context, new FilterCriteria("Url", FilterOperation.GreaterThan, null)), Is.Empty);
    }

    [Test]
    public void Range_WithBoolean_ThrowsArgumentException()
    {
        using var context = CreateContext(nameof(Range_WithBoolean_ThrowsArgumentException));

        var exception = Assert.Throws<ArgumentException>(() => GetIds(context, new FilterCriteria("IsFragile", FilterOperation.GreaterThan, false)));

        Assert.That(exception?.Message, Does.Contain("IsFragile").And.Contain(nameof(Boolean)));
    }

    [TestCase(DateTimeKind.Unspecified)]
    [TestCase(DateTimeKind.Utc)]
    public void Range_WithDateTimeForDateTimeOffset_ComparesUtc(DateTimeKind kind)
    {
        using var context = CreateContext($"{nameof(Range_WithDateTimeForDateTimeOffset_ComparesUtc)}_{kind}");

        Assert.That(GetIds(context, new FilterCriteria("DispatchMoment", FilterOperation.GreaterThanOrEqual, new DateTime(2026, 2, 1, 12, 0, 0, kind))), Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void Equal_WithLocalDateTimeForDateTimeOffset_ComparesInstant()
    {
        using var context = CreateContext(nameof(Equal_WithLocalDateTimeForDateTimeOffset_ComparesInstant));

        Assert.That(GetIds(context, new FilterCriteria("DispatchMoment", new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc).ToLocalTime())), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithDateOnlyForDateTime_ComparesMidnight()
    {
        using var context = CreateContext(nameof(Equal_WithDateOnlyForDateTime_ComparesMidnight));

        Assert.That(GetIds(context, new FilterCriteria("DueMoment", new DateOnly(2026, 2, 1))), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithMidnightDateTimeForDateOnly_ReturnsMatch()
    {
        using var context = CreateContext(nameof(Equal_WithMidnightDateTimeForDateOnly_ReturnsMatch));

        Assert.That(GetIds(context, new FilterCriteria("DispatchDay", new DateTime(2026, 2, 1))), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Equal_WithTimeOfDayForDateOnly_ThrowsArgumentException()
    {
        using var context = CreateContext(nameof(Equal_WithTimeOfDayForDateOnly_ThrowsArgumentException));

        Assert.Throws<ArgumentException>(() => GetIds(context, new FilterCriteria("DispatchDay", new DateTime(2026, 2, 1, 8, 0, 0))));
    }

    private static TestDbContext CreateContext(String name, QueryExpressionRecorder? recorder = null)
    {
        var builder = new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(name);
        if (recorder is not null)
            builder.AddInterceptors(recorder);

        var context = new TestDbContext(builder.Options);

        context.Shipments.Add(new ShipmentRecord { Id = 1, DispatchDay = new DateOnly(2026, 1, 1), DispatchMoment = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero), DueMoment = new DateTime(2026, 1, 1), Priority = 5, ReportedState = ShipmentState.Pending, State = ShipmentState.Pending, TrackingCode = FirstCode, Url = "https://first.example", URL = "HTTPS://FIRST.EXAMPLE" });
        context.Shipments.Add(new ShipmentRecord { Id = 2, DispatchDay = new DateOnly(2026, 2, 1), DispatchMoment = new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero), DueMoment = new DateTime(2026, 2, 1), PreviousState = ShipmentState.Pending, Priority = 7, ReportedState = ShipmentState.Shipped, State = ShipmentState.Shipped, TrackingCode = SecondCode, Url = "https://second.example", URL = "HTTPS://SECOND.EXAMPLE" });
        context.Shipments.Add(new ShipmentRecord { Id = 3, DispatchDay = new DateOnly(2026, 3, 1), DispatchMoment = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), DueMoment = new DateTime(2026, 3, 1), PreviousState = ShipmentState.Shipped, ReportedState = ShipmentState.Delivered, State = ShipmentState.Delivered, TrackingCode = Guid.NewGuid(), Url = "https://third.example", URL = "HTTPS://THIRD.EXAMPLE" });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        return context;
    }

    private static IReadOnlyList<Int32> GetIds(TestDbContext context, FilterCriteria criteria)
    {
        var handler = new RetrievalHandler<ShipmentRecord, Int32, TestDbContext>();

        return [.. handler.GetList([criteria], context).Select(t => t.Id).Order()];
    }
}
