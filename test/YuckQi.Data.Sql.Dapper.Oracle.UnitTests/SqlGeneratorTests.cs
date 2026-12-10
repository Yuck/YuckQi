using System.Text.RegularExpressions;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Domain.ValueObjects;
using Annotations = System.ComponentModel.DataAnnotations.Schema;

namespace YuckQi.Data.Sql.Dapper.Oracle.UnitTests;

public class SqlGeneratorTests
{
    [Test]
    public void GenerateCountQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateCountQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select count(*) from \"SurLaTable\" where (\"Id\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Id\" = :p0)"));
    }

    [Test]
    public void GenerateSearchQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var page = new Page(2, 50);
        var sort = new List<SortCriteria> { new("Name", SortOrder.Descending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" = :p0) order by \"Name\" desc nulls last, \"Id\" offset 50 rows fetch first 50 rows only"));
    }

    [Test]
    public void GenerateGetQuery_WithEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithEqualOperation_AndNullValue_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", null) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_WithNotEqualOperation_IncludesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" != :p0 or \"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_WithNotEqualOperation_AndNullValue_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, null) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" is not null)"));
    }

    [Test]
    public void GenerateGetQuery_WithGreaterThanOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.GreaterThan, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" > :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithGreaterThanOrEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.GreaterThanOrEqual, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" >= :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithLessThanOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.LessThan, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" < :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithLessThanOrEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.LessThanOrEqual, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" <= :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithContainsOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (lower(\"Name\") like lower(:p0) escape '\\')"));
    }

    [Test]
    public void GenerateGetQuery_WithContainsOperation_AndNullValue_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, null) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new[] { "Bill", "Billy", "Mac", "Buddy" }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" in (:p0_0,:p0_1,:p0_2,:p0_3))"));
    }

    [Test]
    public void GenerateGetQuery_WithThousandInValues_UsesOneList()
    {
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery([new FilterCriteria("Id", FilterOperation.In, Enumerable.Range(0, 1000).ToArray())]);

        Assert.That(sql.Split("\"Id\" in (").Length - 1, Is.EqualTo(1));
    }

    [Test]
    public void GenerateGetQuery_WithMoreThanThousandInValues_SplitsList()
    {
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery([new FilterCriteria("Id", FilterOperation.In, Enumerable.Range(0, 2001).ToArray())]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sql, Does.Contain("where (\"Id\" in (:p0_0,"));
            Assert.That(sql, Does.Contain(":p0_999) or \"Id\" in (:p0_1000,"));
            Assert.That(sql, Does.EndWith(":p0_1999) or \"Id\" in (:p0_2000))"));
        }
    }

    [Test]
    public void GenerateGetQuery_WithMoreThanThousandInValuesAndNull_SplitsListAndMatchesNull()
    {
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery([new FilterCriteria("Name", FilterOperation.In, Enumerable.Range(0, 1001).Select(t => $"{t}").Append(null).ToArray())]);

        Assert.That(sql, Does.EndWith(":p0_999) or \"Name\" in (:p0_1000) or \"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndEmptySet_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String[] { }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" in (null))"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndInvalidParameter_IsNotValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, 1234) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " "); });
    }

    [Test]
    public void GenerateCountQuery_WithUnknownFieldName_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name\"; drop table \"SurLaTable\"; --", 1) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateCountQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithUnknownFieldName_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name\"; drop table \"SurLaTable\"; --", 1) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateSearchQuery_WithUnknownSortExpression_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("Name\"; drop table \"SurLaTable\"; --", SortOrder.Ascending) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateSearchQuery(parameters, page, sort); });
    }

    [Test]
    public void GenerateGetQuery_WithDifferentlyCasedFieldName_FiltersOnPropertyColumn()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithColumnMappedField_FiltersOnColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = new[] { new FilterCriteria("DisplayName", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"display_name\" \"DisplayName\" from \"ColumnMapped\" where (\"display_name\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithColumnNameAsFieldName_FiltersOnColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = new[] { new FilterCriteria("display_name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"display_name\" \"DisplayName\" from \"ColumnMapped\" where (\"display_name\" = :p0)"));
    }

    [Test]
    public void GenerateSearchQuery_WithColumnMappedSort_OrdersByColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("DisplayName", SortOrder.Ascending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"display_name\" \"DisplayName\" from \"ColumnMapped\" order by \"display_name\" nulls first, \"Id\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateGetQuery_WithQuoteCharacterInColumnName_EscapesIdentifier()
    {
        var generator = new SqlGenerator<QuotedColumnRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"odd\"\"name\" \"Name\" from \"QuotedColumn\" where (\"odd\"\"name\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithUnmappedProperties_SelectsOnlyMappedColumns()
    {
        var generator = new SqlGenerator<UnmappedRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\", \"Code\" from \"Unmapped\" where (\"Id\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithNotMappedFieldName_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<UnmappedRecord>();
        var parameters = new[] { new FilterCriteria("Ignored", 1) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithComputedFieldName_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<UnmappedRecord>();
        var parameters = new[] { new FilterCriteria("Display", "Some Guy") };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithDataAnnotationsAttributes_UsesTableSchemaAndColumn()
    {
        var generator = new SqlGenerator<AnnotatedRecord>();
        var parameters = new[] { new FilterCriteria("DisplayName", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"display_name\" \"DisplayName\" from \"sales\".\"customers\" where (\"display_name\" = :p0)"));
    }

    [Test]
    public void GenerateGetQuery_WithMultipleCriteriaOnSameField_BindsEachCriterionSeparately()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.GreaterThanOrEqual, 18), new FilterCriteria("Id", FilterOperation.LessThanOrEqual, 65) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Id\" >= :p0) and (\"Id\" <= :p1)"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperationFollowedByOtherCriterion_UsesDistinctParameterNames()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new[] { "Bill", "Mac" }), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" in (:p0_0,:p0_1)) and (\"Id\" = :p1)"));
    }

    [Test]
    public void GenerateGetQuery_WithNullValueFollowedByOtherCriterion_KeepsPositionalParameterNames()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", null), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" is null) and (\"Id\" = :p1)"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndStringValue_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, "ABC") };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndByteArrayValue_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new Byte[] { 1, 2, 3 }) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithNullValues_ParameterNamesMatchDynamicParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", null), new FilterCriteria("Name", FilterOperation.NotEqual, null), new FilterCriteria("Id", FilterOperation.GreaterThan, null), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters);
        var bound = parameters.ToDynamicParameters().ParameterNames.ToList();
        var referenced = Regex.Matches(sql, @":(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound, Is.EqualTo(new[] { "p3" }));
            Assert.That(referenced, Is.EqualTo(bound));
        }
    }

    [TestCase(FilterOperation.Equal, "(\"Name\" = :p0 or \"Name\" is null)")]
    [TestCase(FilterOperation.NotEqual, "(\"Name\" != :p0 or \"Name\" is not null)")]
    public void GenerateGetQuery_WithEmptyString_ComparesWithNull(FilterOperation operation, String expected)
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var sql = generator.GenerateGetQuery([new FilterCriteria("Name", operation, "")]);

        Assert.That(sql, Does.EndWith($"where {expected}"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndEmptyString_MatchesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var sql = generator.GenerateGetQuery([new FilterCriteria("Name", FilterOperation.In, new[] { "", "Bill" })]);

        Assert.That(sql, Does.EndWith("where (\"Name\" in (:p0_0,:p0_1) or \"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_ParameterNames_MatchDynamicParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.GreaterThan, 1), new FilterCriteria("Name", FilterOperation.In, new[] { "Bill", "Mac" }), new FilterCriteria("Name", FilterOperation.Contains, "Guy") };
        var sql = generator.GenerateGetQuery(parameters);
        var bound = parameters.ToDynamicParameters().ParameterNames.ToList();
        var referenced = Regex.Matches(sql, @":(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(bound, Is.EqualTo(new[] { "p0", "p1_0", "p1_1", "p2" }));
            Assert.That(referenced, Is.EqualTo(bound));
        });
    }

    [Test]
    public void GenerateGetQuery_WithReservedWordFieldNames_UsesPositionalBindNames()
    {
        var generator = new SqlGenerator<ReservedWordRecord>();
        var parameters = new[] { new FilterCriteria("Date", new DateTime(2026, 1, 1)), new FilterCriteria("Level", 3) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Date\", \"Level\" from \"ReservedWord\" where (\"Date\" = :p0) and (\"Level\" = :p1)"));
    }

    [Test]
    public void GenerateSearchQuery_WithoutSort_OrdersByIdColumn()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" order by \"Id\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateSearchQuery_WithoutSort_OrdersByKeyColumns()
    {
        var generator = new SqlGenerator<KeyedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"TenantId\", \"record_code\" \"Code\", \"Id\" from \"Keyed\" order by \"TenantId\", \"record_code\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateSearchQuery_WithoutSortOrKey_IsValid()
    {
        var generator = new SqlGenerator<QuotedColumnRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"odd\"\"name\" \"Name\" from \"QuotedColumn\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateSearchQuery_WithSorts_OrdersNullsLowest()
    {
        var generator = new SqlGenerator<SortableRecord>();
        var sort = new List<SortCriteria> { new("Age", SortOrder.Ascending), new("Name", SortOrder.Descending), new("Code", SortOrder.Ascending), new("Id", SortOrder.Ascending) };
        var sql = generator.GenerateSearchQuery([], new Page(1, 10), sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Does.Contain("order by \"Age\" nulls first, \"Name\" desc nulls last, \"Code\", \"Id\" "));
    }

    [Test]
    public void GenerateSearchQuery_WithSort_AddsOtherKeyColumns()
    {
        var generator = new SqlGenerator<KeyedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("Id", SortOrder.Descending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"TenantId\", \"record_code\" \"Code\", \"Id\" from \"Keyed\" order by \"Id\" desc, \"TenantId\", \"record_code\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndNullElement_MatchesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { null, "Bill", "Mac" }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" in (:p0_1,:p0_2) or \"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndOnlyNullElements_MatchesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { null }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Name\" is null)"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndNullElement_ParameterNamesMatchDynamicParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { "Bill", null, "Mac" }), new FilterCriteria("Name", FilterOperation.In, new String?[] { null }), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters);
        var bound = parameters.ToDynamicParameters().ParameterNames.ToList();
        var referenced = Regex.Matches(sql, @":(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(bound, Is.EqualTo(new[] { "p0_0", "p0_2", "p2" }));
            Assert.That(referenced, Is.EqualTo(bound));
        });
    }

    [Test]
    public void GenerateGetQuery_WithFoldedCasing_FoldsTableSchemaAndColumnsButNotAliases()
    {
        var generator = new SqlGenerator<AnnotatedRecord>(IdentifierCasing.Fold);
        var parameters = new[] { new FilterCriteria("DisplayName", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"ID\", \"DISPLAY_NAME\" \"DisplayName\" from \"SALES\".\"CUSTOMERS\" where (\"DISPLAY_NAME\" = :p0)"));
    }

    [Test]
    public void GenerateCountQuery_WithFoldedCasing_FoldsIdentifiers()
    {
        var generator = new SqlGenerator<SurLaTableRecord>(IdentifierCasing.Fold);
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateCountQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select count(*) from \"SURLATABLE\" where (\"NAME\" = :p0)"));
    }

    [Test]
    public void GenerateSearchQuery_WithFoldedCasing_FoldsKeyOrdering()
    {
        var generator = new SqlGenerator<SurLaTableRecord>(IdentifierCasing.Fold);
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateSearchQuery(parameters, new Page(1, 10), []).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"ID\", \"NAME\" from \"SURLATABLE\" where (\"NAME\" = :p0) order by \"ID\" offset 0 rows fetch first 10 rows only"));
    }

    [Test]
    public void GenerateGetQuery_WithPreservedCasing_QuotesNamesAsWritten()
    {
        var generator = new SqlGenerator<SurLaTableRecord>(IdentifierCasing.Preserve);
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"SurLaTable\" where (\"Id\" = :p0)"));
    }

    [Table("SurLaTable")]
    public class SurLaTableRecord
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Table("ColumnMapped")]
    public class ColumnMappedRecord
    {
        public Int32 Id { get; set; }

        [Column("display_name")]
        public String DisplayName { get; set; } = String.Empty;
    }

    public class SortableRecord
    {
        public Int32 Id { get; set; }

        public Int32? Age { get; set; }

        [Required]
        public String Code { get; set; } = String.Empty;

        public String Name { get; set; } = String.Empty;
    }

    [Table("QuotedColumn")]
    public class QuotedColumnRecord
    {
        [Column("odd\"name")]
        public String Name { get; set; } = String.Empty;
    }

    [Table("Unmapped")]
    public class UnmappedRecord(String code)
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;

        public String Code { get; } = code;

        public String Display => $"{Code}: {Name}";

        [NotMapped]
        public String Ignored { get; set; } = String.Empty;

        [Annotations.NotMapped]
        public String AlsoIgnored { get; set; } = String.Empty;
    }

    [Annotations.Table("customers", Schema = "sales")]
    public class AnnotatedRecord
    {
        public Int32 Id { get; set; }

        [Annotations.Column("display_name")]
        public String DisplayName { get; set; } = String.Empty;
    }

    [Table("ReservedWord")]
    public class ReservedWordRecord
    {
        public DateTime Date { get; set; }

        public Int32 Level { get; set; }
    }

    [Table("Keyed")]
    public class KeyedRecord
    {
        [Key]
        public Int32 TenantId { get; set; }

        [Key]
        [Column("record_code")]
        public String Code { get; set; } = String.Empty;

        public Int32 Id { get; set; }
    }

    [Test]
    public void GenerateCountQuery_WithNotEqualOperationOnKey_ComparesOnly()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.NotEqual, 1) };
        var sql = generator.GenerateCountQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Does.Contain("where (\"Id\" != :p0)"));
    }
}
