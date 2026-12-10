using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.MemDb.Handlers.Read;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.ValueObjects;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;

namespace YuckQi.Data.MemDb.UnitTests.Handlers.Read;

public class FilteringTests
{
    private static readonly Guid KnownCode = Guid.Parse("6f1c2a43-7d0e-4b6c-9a51-3f0d8e2b1c77");

    [Test]
    public void Search_ByObject_WithInt32ValueOnNullableProperty_ReturnsMatch()
    {
        var found = SearchByObject(new { Age = 30 });

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Search_WithInt64ValueOnInt32Property_ReturnsMatch()
    {
        var found = Search(new FilterCriteria("Rank", 2L));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithDoubleValueOnDecimalProperty_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Score", FilterOperation.GreaterThanOrEqual, 2.5d));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void Search_WithFractionalValueOnInt32Property_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => Search(new FilterCriteria("Rank", FilterOperation.GreaterThan, 1.5d));
    }

    [Test]
    public void Search_WithOverflowingValueOnInt32Property_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => Search(new FilterCriteria("Rank", Int64.MaxValue));
    }

    [Test]
    public void Search_WithUnconvertibleValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => Search(new FilterCriteria("Rank", "abc"));
    }

    [Test]
    public void Search_WithUnconvertibleValue_WhenStoreIsEmpty_ThrowsArgumentException()
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(new ConcurrentDictionary<Int32, Customer>());

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => searcher.Search(new[] { new FilterCriteria("Rank", "abc") }, new Page(1, 10), [], new Object());
    }

    [Test]
    public void Search_WithUnknownField_WhenStoreIsEmpty_ThrowsArgumentException()
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(new ConcurrentDictionary<Int32, Customer>());

        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => searcher.Search(new[] { new FilterCriteria("Missing", 1) }, new Page(1, 10), [], new Object());
    }

    [Test]
    public void Search_WithUnderlyingValueOnEnumProperty_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Status", 1));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void Search_WithNameOnEnumProperty_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Status", "suspended"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithGreaterThanOnEnumProperty_ComparesUnderlyingValues()
    {
        var found = Search(new FilterCriteria("Status", FilterOperation.GreaterThan, CustomerStatus.Pending));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Search_WithLessThanOrEqualOnNullableEnumProperty_ComparesUnderlyingValues()
    {
        var found = Search(new FilterCriteria("PreviousStatus", FilterOperation.LessThanOrEqual, 1));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Search_WithStringValueOnGuidProperty_ReturnsMatch()
    {
        var found = Search(new FilterCriteria("Code", KnownCode.ToString()));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Search_WithNullValueOnValueTypeProperty_ReturnsNoMatches()
    {
        var found = Search(new FilterCriteria("Rank", null));

        Assert.That(found.TotalCount, Is.Zero);
    }

    [Test]
    public void Search_WithNotEqualNullOnValueTypeProperty_ReturnsAllEntities()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.NotEqual, null));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2, 3, 4 }));
    }

    [Test]
    public void Search_WithGreaterThanNullValue_ReturnsNoMatches()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.GreaterThan, null));

        Assert.That(found.TotalCount, Is.Zero);
    }

    [Test]
    public void Search_WithNullValueOnNullableProperty_ReturnsNullEntities()
    {
        var found = Search(new FilterCriteria("Age", null));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Search_WithInFilterOfObjects_ConvertsEachValue()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.In, new List<Object> { 1L, 3, "4" }));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3, 4 }));
    }

    [Test]
    public void Search_WithInFilterOfInt32OnNullableProperty_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Age", FilterOperation.In, new[] { 30, 50 }));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 4 }));
    }

    [Test]
    public void Search_WithInFilterContainingNull_MatchesNullValues()
    {
        var found = Search(new FilterCriteria("Age", FilterOperation.In, new Object?[] { null, 30 }));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void Search_WithInFilterContainingNull_OnValueTypeProperty_IgnoresNull()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.In, new Object?[] { null, 2 }));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithInFilterOfEnumValues_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Status", FilterOperation.In, new Object[] { 0, "Suspended" }));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2, 4 }));
    }

    [Test]
    public void Search_WithInFilterOfScalar_MatchesAsEqual()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.In, 2));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithInFilterOfString_MatchesWholeString()
    {
        var found = Search(new FilterCriteria("Name", FilterOperation.In, "Ann"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Search_WithEmptyInFilter_ReturnsNoMatches()
    {
        var found = Search(new FilterCriteria("Rank", FilterOperation.In, Array.Empty<Int32>()));

        Assert.That(found.TotalCount, Is.Zero);
    }

    [Test]
    public void Search_WithInFilter_EnumeratesValuesOncePerQuery()
    {
        var values = new CountingEnumerable([1, 2]);
        var entities = CreateCustomers();
        for (var i = 10; i < 1000; i++)
            entities[i] = new Customer { Identifier = i, Rank = i };

        var searcher = new SearchHandler<Customer, Int32, Object>(entities);
        var parameters = new[] { new FilterCriteria("Rank", FilterOperation.In, values) };

        var found = searcher.Search(parameters, new Page(1, 10), [], new Object());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(found.TotalCount, Is.EqualTo(2));
            Assert.That(values.Enumerations, Is.EqualTo(1));
        }
    }

    [Test]
    public void Search_WithReusedCriteriaCollection_UsesCurrentCriteria()
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(CreateCustomers());
        var parameters = new List<FilterCriteria> { new("Rank", FilterOperation.GreaterThan, 1) };
        var page = new Page(1, 10);
        var sort = new[] { new SortCriteria("Identifier", SortOrder.Ascending) };

        var first = searcher.Search(parameters, page, sort, new Object());
        parameters.Add(new FilterCriteria("Rank", FilterOperation.LessThan, 4));
        var second = searcher.Search(parameters, page, sort, new Object());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.TotalCount, Is.EqualTo(3));
            Assert.That(second.TotalCount, Is.EqualTo(2));
            Assert.That(Identifiers(second), Is.EqualTo(new[] { 2, 3 }));
        }
    }

    [Test]
    public void Search_WithNestedPath_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Address.City", "Oslo"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void Search_WithNestedPath_WhenIntermediateIsNull_DoesNotMatch()
    {
        var found = Search(new FilterCriteria("Address.Zip", FilterOperation.GreaterThan, 0));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Search_WithNestedPath_WhenIntermediateIsNull_MatchesNullValue()
    {
        var found = Search(new FilterCriteria("Address.City", null));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void Search_WithNestedPath_NotEqual_MatchesNullIntermediate()
    {
        var found = Search(new FilterCriteria("Address.City", FilterOperation.NotEqual, "Oslo"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2, 4 }));
    }

    [Test]
    public void Search_WithNestedPath_ContainsAndIn_ReturnsMatches()
    {
        var contains = Search(new FilterCriteria("Address.City", FilterOperation.Contains, "erg"));
        var @in = Search(new FilterCriteria("Address.Zip", FilterOperation.In, new[] { 5000L }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(contains), Is.EqualTo(new[] { 2 }));
            Assert.That(Identifiers(@in), Is.EqualTo(new[] { 2 }));
        }
    }

    [Test]
    public void Search_WithContainsOnNullReferenceProperty_DoesNotMatchOrThrow()
    {
        var found = Search(new FilterCriteria("Website", FilterOperation.Contains, "example"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void Search_WithContainsOnNullStringProperty_DoesNotMatchEmptyText()
    {
        var found = Search(new FilterCriteria("Name", FilterOperation.Contains, String.Empty));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Search_WithContainsOnNullableValueProperty_MatchesText()
    {
        var found = Search(new FilterCriteria("Age", FilterOperation.Contains, "0"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 2, 4 }));
    }

    [Test]
    public void Search_WithContains_DefaultsToCaseInsensitive()
    {
        var found = Search(new FilterCriteria("Name", FilterOperation.Contains, "ANN"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Search_WithOrdinalContainsComparison_IsCaseSensitive()
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(CreateCustomers(), StringComparison.Ordinal);
        var sort = new[] { new SortCriteria("Identifier", SortOrder.Ascending) };

        var upper = searcher.Search(new[] { new FilterCriteria("Name", FilterOperation.Contains, "ANN") }, new Page(1, 10), sort, new Object());
        var exact = searcher.Search(new[] { new FilterCriteria("Name", FilterOperation.Contains, "Ann") }, new Page(1, 10), sort, new Object());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(upper.TotalCount, Is.Zero);
            Assert.That(Identifiers(exact), Is.EqualTo(new[] { 1 }));
        }
    }

    [Test]
    public void SearchHandler_WithUndefinedContainsComparison_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(Act);

        return;

        void Act() => _ = new SearchHandler<Customer, Int32, Object>(CreateCustomers(), (StringComparison) 99);
    }

    [Test]
    public void RetrievalHandler_WithUndefinedContainsComparison_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(Act);

        return;

        void Act() => _ = new RetrievalHandler<Customer, Int32, Object>(CreateCustomers(), (StringComparison) 99);
    }

    [Test]
    public void GetList_WithConvertedAndNestedFilters_ReturnsMatches()
    {
        var retriever = new RetrievalHandler<Customer, Int32, Object>(CreateCustomers());
        var parameters = new[] { new FilterCriteria("Address.City", "Oslo"), new FilterCriteria("Status", FilterOperation.In, new List<Object> { 1L }) };

        var found = retriever.GetList(parameters, new Object());

        Assert.That(found.Select(t => t.Identifier).Order(), Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void Get_WithOrdinalContainsComparison_IsCaseSensitive()
    {
        var retriever = new RetrievalHandler<Customer, Int32, Object>(CreateCustomers(), StringComparison.Ordinal);

        var upper = retriever.Get(new[] { new FilterCriteria("Name", FilterOperation.Contains, "ANN") }, new Object());
        var exact = retriever.Get(new[] { new FilterCriteria("Name", FilterOperation.Contains, "Ann") }, new Object());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(upper, Is.Null);
            Assert.That(exact?.Identifier, Is.EqualTo(1));
        }
    }

    [Test]
    public void Search_WithDoubleValueOnSingleProperty_ReturnsMatches()
    {
        var equal = Search(new FilterCriteria("Weight", 0.1d));
        var less = Search(new FilterCriteria("Weight", FilterOperation.LessThan, 0.25d));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(equal), Is.EqualTo(new[] { 1 }));
            Assert.That(Identifiers(less), Is.EqualTo(new[] { 1, 2 }));
        }
    }

    [Test]
    public void Search_WithEnumValueOnInt32Property_ReturnsMatch()
    {
        var found = Search(new FilterCriteria("Rank", CustomerStatus.Suspended));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithWholeDoubleValueOnInt32Property_ReturnsMatch()
    {
        var found = Search(new FilterCriteria("Rank", 2.0d));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void Search_WithFractionalDecimalValueOnInt32Property_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => Search(new FilterCriteria("Rank", 1.5m));
    }

    [Test]
    public void Search_WithUtcStringOnDateTimeProperty_ReturnsMatch()
    {
        var found = Search(new FilterCriteria("JoinedAt", "2024-01-01T00:00:00Z"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Search_WithOffsetStringOnDateTimeProperty_ComparesAsUtc()
    {
        var found = Search(new FilterCriteria("JoinedAt", FilterOperation.GreaterThanOrEqual, "2024-02-01T02:00:00+02:00"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 2, 3, 4 }));
    }

    [Test]
    public void Search_WithUnzonedStringOnDateTimeProperty_ComparesAsWritten()
    {
        var found = Search(new FilterCriteria("JoinedAt", "2024-03-01T00:00:00"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Search_WithEqualityOnObjectProperty_ComparesValues()
    {
        var equal = Search(new FilterCriteria("Tag", 5));
        var notEqual = Search(new FilterCriteria("Tag", FilterOperation.NotEqual, 5));
        var @in = Search(new FilterCriteria("Tag", FilterOperation.In, new Object[] { 5, "five" }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(equal), Is.EqualTo(new[] { 1 }));
            Assert.That(Identifiers(notEqual), Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That(Identifiers(@in), Is.EqualTo(new[] { 1, 2 }));
        }
    }

    [Test]
    public void Search_WithNonPublicProperty_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(Act);

        return;

        void Act() => Search(new FilterCriteria("Secret", "hidden"));
    }

    [Test]
    public void Search_WithInFilterOfStringOnCharProperty_MatchesEachCharacter()
    {
        var found = Search(new FilterCriteria("Grade", FilterOperation.In, "AC"));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3 }));
    }

    [Test]
    public void Handlers_KeepSingleArgumentConstructors()
    {
        var parameters = new[] { typeof(ConcurrentDictionary<Int32, Customer>) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(typeof(SearchHandler<Customer, Int32, Object>).GetConstructor(parameters), Is.Not.Null);
            Assert.That(typeof(RetrievalHandler<Customer, Int32, Object>).GetConstructor(parameters), Is.Not.Null);
        }
    }

    [Test]
    public void Search_WithContainsOnCollection_ThrowsArgumentException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Labels", FilterOperation.Contains, "String")));
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Name", FilterOperation.Contains, new List<String> { "Ann" })));
        }
    }

    [TestCase("de-DE")]
    [TestCase("en-US")]
    [TestCase("sv-SE")]
    public void Search_WithContainsOnNumber_IgnoresCulture(String culture)
    {
        var previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            var byText = Search(new FilterCriteria("Score", FilterOperation.Contains, "1.5"));
            var byNumber = Search(new FilterCriteria("Score", FilterOperation.Contains, 1.5d));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Identifiers(byText), Is.EqualTo(new[] { 1 }));
                Assert.That(Identifiers(byNumber), Is.EqualTo(new[] { 1 }));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public void Search_WithOutOfRangeValueOnEnumProperty_ThrowsArgumentException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Status", 4294967297L)));
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Status", 1.5d)));
        }
    }

    [Test]
    public void Search_WithWholeDoubleOnEnumProperty_ReturnsMatches()
    {
        var found = Search(new FilterCriteria("Status", 1.0d));

        Assert.That(Identifiers(found), Is.EqualTo(new[] { 1, 3 }));
    }

    [TestCase(FilterOperation.GreaterThan, new[] { 2, 3 })]
    [TestCase(FilterOperation.GreaterThanOrEqual, new[] { 2, 3 })]
    [TestCase(FilterOperation.LessThan, new[] { 1 })]
    [TestCase(FilterOperation.LessThanOrEqual, new[] { 1 })]
    public void Search_WithOrderingOnStringProperty_ComparesByOrdinalAndSkipsNull(FilterOperation operation, Int32[] expected)
    {
        var found = Search(new FilterCriteria("Name", operation, "Az"));

        Assert.That(Identifiers(found), Is.EqualTo(expected));
    }

    [Test]
    public void Search_WithOrderingOnStringProperty_IncludesEqualValue()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(Search(new FilterCriteria("Name", FilterOperation.GreaterThan, "Bob"))), Is.EqualTo(new[] { 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Name", FilterOperation.GreaterThanOrEqual, "Bob"))), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Name", FilterOperation.LessThan, "a"))), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Name", FilterOperation.GreaterThan, null))), Is.Empty);
            Assert.That(Identifiers(Search(new FilterCriteria("Address.City", FilterOperation.LessThan, "C"))), Is.EqualTo(new[] { 2 }));
        }
    }

    [Test]
    public void Search_WithOrderingOnComparableProperties_UsesTheirOrder()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(Search(new FilterCriteria("IsPreferred", FilterOperation.GreaterThan, false))), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("IsPreferred", FilterOperation.GreaterThan, null))), Is.Empty);
            Assert.That(Identifiers(Search(new FilterCriteria("Level", FilterOperation.GreaterThanOrEqual, new CustomerLevel(2)))), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("PreviousLevel", FilterOperation.LessThan, new CustomerLevel(2)))), Is.EqualTo(new[] { 1 }));
        }
    }

    [Test]
    public void Search_WithOrderingOnPropertyWithoutOrder_ThrowsArgumentException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Address", FilterOperation.GreaterThan, new CustomerAddress())));
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Position", FilterOperation.LessThan, new CustomerPosition())));
            Assert.Throws<ArgumentException>(() => Search(new FilterCriteria("Tag", FilterOperation.LessThan, 1)));
        }
    }

    [Test]
    public void Search_WithEqualityOnPropertiesWithoutOperators_ComparesWithEquals()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Identifiers(Search(new FilterCriteria("Balance", new CustomerBalance(1)))), Is.EqualTo(new[] { 1 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Balance", FilterOperation.NotEqual, new CustomerBalance(1)))), Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Balance", null))), Is.EqualTo(new[] { 4 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Position", new CustomerPosition { X = 2 }))), Is.EqualTo(new[] { 2 }));
            Assert.That(Identifiers(Search(new FilterCriteria("Position", FilterOperation.NotEqual, new CustomerPosition { X = 2 }))), Is.EqualTo(new[] { 1, 3, 4 }));
            Assert.That(Identifiers(Search(new FilterCriteria("PreviousPosition", null))), Is.EqualTo(new[] { 4 }));
            Assert.That(Identifiers(Search(new FilterCriteria("PreviousPosition", new CustomerPosition { X = 3 }))), Is.EqualTo(new[] { 3 }));
            Assert.That(Identifiers(Search(new FilterCriteria("IsPreferred", true))), Is.EqualTo(new[] { 1, 3 }));
        }
    }

    [Test]
    public void Search_WithEqualityOnIdentifierWithoutOperators_ReturnsMatch()
    {
        var entities = new ConcurrentDictionary<CustomerPosition, Place>();

        for (var i = 1; i <= 3; i++)
            entities[new CustomerPosition { X = i }] = new Place { Identifier = new CustomerPosition { X = i } };

        var found = new SearchHandler<Place, CustomerPosition, Object>(entities).Search([new FilterCriteria("Identifier", new CustomerPosition { X = 2 })], new Page(1, 10), [], new Object());

        Assert.That(found.Items.Select(t => t.Identifier.X), Is.EqualTo(new[] { 2 }));
    }

    private static ConcurrentDictionary<Int32, Customer> CreateCustomers()
    {
        var customers = new[]
        {
            new Customer { Identifier = 1, Name = "Ann", Age = 30, Rank = 1, Score = 1.5m, Status = CustomerStatus.Active, PreviousStatus = CustomerStatus.Active, Address = new CustomerAddress { City = "Oslo", Zip = 150 }, Website = new Uri("https://example.com/ann"), Grade = 'A', JoinedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), Tag = 5, Weight = 0.1f },
            new Customer { Identifier = 2, Name = "Bob", Age = 40, Rank = 2, Score = 2.5m, Status = CustomerStatus.Suspended, PreviousStatus = CustomerStatus.Suspended, Address = new CustomerAddress { City = "Bergen", Zip = 5000 }, Website = new Uri("https://example.com/bob"), Grade = 'B', JoinedAt = new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc), Tag = "five", Weight = 0.2f },
            new Customer { Identifier = 3, Name = "Cy", Age = null, Rank = 3, Score = 3.5m, Status = CustomerStatus.Active, Code = KnownCode, Address = new CustomerAddress { City = "Oslo", Zip = 151 }, Grade = 'C', JoinedAt = new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc), Tag = 6, Weight = 0.3f },
            new Customer { Identifier = 4, Name = null, Age = 50, Rank = 4, Score = 0.5m, Status = CustomerStatus.Pending, Address = null, Grade = 'D', JoinedAt = new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc), Tag = null, Weight = 0.4f }
        };

        foreach (var customer in customers)
        {
            customer.Balance = customer.Identifier == 4 ? null : new CustomerBalance(customer.Identifier);
            customer.IsPreferred = customer.Identifier % 2 == 1;
            customer.Level = new CustomerLevel(customer.Identifier == 4 ? 0 : customer.Identifier);
            customer.Position = new CustomerPosition { X = customer.Identifier };
            customer.PreviousLevel = customer.Identifier == 4 ? null : customer.Level;
            customer.PreviousPosition = customer.Identifier == 4 ? null : customer.Position;
        }

        return new ConcurrentDictionary<Int32, Customer>(customers.Select(t => new KeyValuePair<Int32, Customer>(t.Identifier, t)));
    }

    private static IEnumerable<Int32> Identifiers(IPage<Customer> found)
    {
        return found.Items.Select(t => t.Identifier);
    }

    private static IPage<Customer> Search(params FilterCriteria[] parameters)
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(CreateCustomers());
        var sort = new[] { new SortCriteria("Identifier", SortOrder.Ascending) };

        return searcher.Search(parameters, new Page(1, 50), sort, new Object());
    }

    private static IPage<Customer> SearchByObject(Object parameters)
    {
        var searcher = new SearchHandler<Customer, Int32, Object>(CreateCustomers());
        var sort = new[] { new SortCriteria("Identifier", SortOrder.Ascending) };

        return searcher.Search(parameters, new Page(1, 50), sort, new Object());
    }

    public enum CustomerStatus
    {
        Pending = 0,
        Active = 1,
        Suspended = 2
    }

    public record Customer : DomainEntityBase<Int32>
    {
        public CustomerAddress? Address { get; set; }

        public Int32? Age { get; set; }

        public CustomerBalance? Balance { get; set; }

        public Guid Code { get; set; }

        public Char Grade { get; set; }

        public Boolean IsPreferred { get; set; }

        public DateTime JoinedAt { get; set; }

        public List<String> Labels { get; set; } = [];

        public CustomerLevel Level { get; set; }

        public String? Name { get; set; }

        public CustomerPosition Position { get; set; }

        public CustomerLevel? PreviousLevel { get; set; }

        public CustomerPosition? PreviousPosition { get; set; }

        public CustomerStatus? PreviousStatus { get; set; }

        public Int32 Rank { get; set; }

        public Decimal Score { get; set; }

        public CustomerStatus Status { get; set; }

        public Object? Tag { get; set; }

        public Uri? Website { get; set; }

        public Single Weight { get; set; }

        private String Secret { get; } = "hidden";
    }

    public record CustomerAddress
    {
        public String City { get; set; } = String.Empty;

        public Int32 Zip { get; set; }
    }

    public sealed class CustomerBalance(Decimal amount) : IEquatable<CustomerBalance>
    {
        private readonly Decimal _amount = amount;

        public Boolean Equals(CustomerBalance? other)
        {
            return other is not null && other._amount == _amount;
        }

        public override Boolean Equals(Object? obj)
        {
            return Equals(obj as CustomerBalance);
        }

        public override Int32 GetHashCode()
        {
            return _amount.GetHashCode();
        }
    }

    public readonly record struct CustomerLevel(Int32 Value) : IComparable<CustomerLevel>
    {
        public Int32 CompareTo(CustomerLevel other)
        {
            return Value.CompareTo(other.Value);
        }
    }

    public struct CustomerPosition : IEquatable<CustomerPosition>
    {
        public Int32 X { get; set; }

        public readonly Boolean Equals(CustomerPosition other)
        {
            return X == other.X;
        }

        public override readonly Boolean Equals(Object? obj)
        {
            return obj is CustomerPosition other && Equals(other);
        }

        public override readonly Int32 GetHashCode()
        {
            return X;
        }
    }

    public record Place : DomainEntityBase<CustomerPosition>;

    public sealed class CountingEnumerable(IEnumerable<Int32> values) : IEnumerable
    {
        public Int32 Enumerations { get; private set; }

        public IEnumerator GetEnumerator()
        {
            Enumerations++;

            return values.GetEnumerator();
        }
    }
}
