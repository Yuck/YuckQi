using System.Text.RegularExpressions;
using NUnit.Framework;
using YuckQi.Data.Filtering;
using YuckQi.Data.Sorting;
using YuckQi.Data.Sql.Dapper.Filtering.Extensions;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Domain.ValueObjects;
using Annotations = System.ComponentModel.DataAnnotations.Schema;

namespace YuckQi.Data.Sql.Dapper.SqlServer.UnitTests;

public class SqlGeneratorTests
{
    [Test]
    public void GenerateCountQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateCountQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select count(*) from [SurLaTable] where ([Id] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Id] = @p0);"));
    }

    [Test]
    public void GenerateSearchQuery_WithSingleParameter_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var page = new Page(2, 50);
        var sort = new List<SortCriteria> { new("Name", SortOrder.Descending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] = @p0) order by [Name] desc, [Id] offset 50 rows fetch first 50 rows only;"));
    }

    [Test]
    public void GenerateGetQuery_WithEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithEqualOperation_AndNullValue_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", null) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] is null);"));
    }

    [Test]
    public void GenerateGetQuery_WithNotEqualOperation_IncludesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] != @p0 or [Name] is null);"));
    }

    [Test]
    public void GenerateGetQuery_WithNotEqualOperation_AndNullValue_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.NotEqual, null) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] is not null);"));
    }

    [Test]
    public void GenerateGetQuery_WithGreaterThanOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.GreaterThan, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] > @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithGreaterThanOrEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.GreaterThanOrEqual, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] >= @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithLessThanOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.LessThan, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] < @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithLessThanOrEqualOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.LessThanOrEqual, 1234) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] <= @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithContainsOperation_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.Contains, "Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where (lower(cast([Name] as nvarchar(max))) like lower(replace(@p0, '[', '\\[')) escape '\\');"));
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

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] in (@p0_0,@p0_1,@p0_2,@p0_3));"));
    }

    [Test]
    public void GenerateGetQuery_WithInValuesAtParameterLimit_UsesOneParameterPerValue()
    {
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery([new FilterCriteria("Id", FilterOperation.In, Enumerable.Range(0, 2098).ToArray())]);

        Assert.That(sql, Does.Contain("@p0_2097").And.Not.Contain("openjson"));
    }

    [Test]
    public void GenerateGetQuery_WithIntegersOverParameterLimit_UsesOneJsonParameter()
    {
        var parameters = new[] { new FilterCriteria("Name", "Bill"), new FilterCriteria("Id", FilterOperation.In, Enumerable.Range(0, 2098).ToArray()) };
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] = @p0) and ([Id] in (select [value] from openjson(@p1) with ([value] bigint '$')));"));
    }

    [Test]
    public void GenerateGetQuery_WithStringsOverParameterLimitAndNull_UsesOneJsonParameterOrNull()
    {
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, Enumerable.Range(0, 3000).Select(t => $"{t}").Append(null).ToArray()) };
        var sql = new SqlGenerator<SurLaTableRecord>().GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] in (select [value] from openjson(@p0) with ([value] nvarchar(max) '$')) or [Name] is null);"));
    }

    [Test]
    public void GenerateGetQuery_WithGuidsOverParameterLimit_UsesUniqueIdentifiers()
    {
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, Enumerable.Range(0, 3000).Select(_ => Guid.NewGuid()).ToArray()) };

        Assert.That(new SqlGenerator<SurLaTableRecord>().GenerateGetQuery(parameters), Does.Contain("openjson(@p0) with ([value] uniqueidentifier '$')"));
    }

    [Test]
    public void GenerateGetQuery_WithDatesOverParameterLimit_UsesOneParameterPerValue()
    {
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, Enumerable.Range(0, 3000).Select(t => DateTime.UnixEpoch.AddDays(t)).ToArray()) };

        Assert.That(new SqlGenerator<SurLaTableRecord>().GenerateGetQuery(parameters), Does.Contain("@p0_2999").And.Not.Contain("openjson"));
    }

    [Test]
    public void GenerateCountQuery_OverParameterLimit_MatchesBoundParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.In, Enumerable.Range(0, 3000).ToArray()), new FilterCriteria("Name", "Bill") };
        var bound = parameters.ToDynamicParameters(generator.DbTypeMap, generator.ParameterLimit).ParameterNames;
        var referenced = Regex.Matches(generator.GenerateCountQuery(parameters), @"@(\w+)").Select(t => t.Groups[1].Value);

        Assert.That(referenced, Is.EquivalentTo(bound));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndEmptySet_IsValid()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String[] { }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] in (null));"));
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
        var parameters = new[] { new FilterCriteria("Name]; drop table [SurLaTable]; --", 1) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateCountQuery(parameters); });
    }

    [Test]
    public void GenerateGetQuery_WithUnknownFieldName_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name]; drop table [SurLaTable]; --", 1) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateGetQuery(parameters); });
    }

    [Test]
    public void GenerateSearchQuery_WithUnknownSortExpression_ThrowsArgumentException()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("Name]; drop table [SurLaTable]; --", SortOrder.Ascending) };

        Assert.Throws<ArgumentException>(() => { _ = generator.GenerateSearchQuery(parameters, page, sort); });
    }

    [Test]
    public void GenerateGetQuery_WithDifferentlyCasedFieldName_FiltersOnPropertyColumn()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithColumnMappedField_FiltersOnColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = new[] { new FilterCriteria("DisplayName", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [display_name] [DisplayName] from [ColumnMapped] where ([display_name] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithColumnNameAsFieldName_FiltersOnColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = new[] { new FilterCriteria("display_name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [display_name] [DisplayName] from [ColumnMapped] where ([display_name] = @p0);"));
    }

    [Test]
    public void GenerateSearchQuery_WithColumnMappedSort_OrdersByColumnName()
    {
        var generator = new SqlGenerator<ColumnMappedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("DisplayName", SortOrder.Ascending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [display_name] [DisplayName] from [ColumnMapped] order by [display_name], [Id] offset 0 rows fetch first 10 rows only;"));
    }

    [Test]
    public void GenerateGetQuery_WithQuoteCharacterInColumnName_EscapesIdentifier()
    {
        var generator = new SqlGenerator<QuotedColumnRecord>();
        var parameters = new[] { new FilterCriteria("Name", "Some Guy") };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [odd]]name] [Name] from [QuotedColumn] where ([odd]]name] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithUnmappedProperties_SelectsOnlyMappedColumns()
    {
        var generator = new SqlGenerator<UnmappedRecord>();
        var parameters = new[] { new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name], [Code] from [Unmapped] where ([Id] = @p0);"));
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

        Assert.That(sql, Is.EqualTo("select [Id], [display_name] [DisplayName] from [sales].[customers] where ([display_name] = @p0);"));
    }

    [Test]
    public void GenerateGetQuery_WithMultipleCriteriaOnSameField_BindsEachCriterionSeparately()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.GreaterThanOrEqual, 18), new FilterCriteria("Id", FilterOperation.LessThanOrEqual, 65) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Id] >= @p0) and ([Id] <= @p1);"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperationFollowedByOtherCriterion_UsesDistinctParameterNames()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new[] { "Bill", "Mac" }), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] in (@p0_0,@p0_1)) and ([Id] = @p1);"));
    }

    [Test]
    public void GenerateGetQuery_WithNullValueFollowedByOtherCriterion_KeepsPositionalParameterNames()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", null), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] is null) and ([Id] = @p1);"));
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
        var referenced = Regex.Matches(sql, @"@(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound, Is.EqualTo(new[] { "p3" }));
            Assert.That(referenced, Is.EqualTo(bound));
        }
    }

    [Test]
    public void GenerateGetQuery_ParameterNames_MatchDynamicParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Id", FilterOperation.GreaterThan, 1), new FilterCriteria("Name", FilterOperation.In, new[] { "Bill", "Mac" }), new FilterCriteria("Name", FilterOperation.Contains, "Guy") };
        var sql = generator.GenerateGetQuery(parameters);
        var bound = parameters.ToDynamicParameters().ParameterNames.ToList();
        var referenced = Regex.Matches(sql, @"@(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(bound, Is.EqualTo(new[] { "p0", "p1_0", "p1_1", "p2" }));
            Assert.That(referenced, Is.EqualTo(bound));
        });
    }

    [Test]
    public void GenerateSearchQuery_WithoutSort_OrdersByIdColumn()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] order by [Id] offset 0 rows fetch first 10 rows only;"));
    }

    [Test]
    public void GenerateSearchQuery_WithoutSort_OrdersByKeyColumns()
    {
        var generator = new SqlGenerator<KeyedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [TenantId], [record_code] [Code], [Id] from [Keyed] order by [TenantId], [record_code] offset 0 rows fetch first 10 rows only;"));
    }

    [Test]
    public void GenerateSearchQuery_WithoutSortOrKey_IsValid()
    {
        var generator = new SqlGenerator<QuotedColumnRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria>();
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [odd]]name] [Name] from [QuotedColumn] order by (select null) offset 0 rows fetch first 10 rows only;"));
    }

    [Test]
    public void GenerateSearchQuery_WithSort_AddsOtherKeyColumns()
    {
        var generator = new SqlGenerator<KeyedRecord>();
        var parameters = Array.Empty<FilterCriteria>();
        var page = new Page(1, 10);
        var sort = new List<SortCriteria> { new("Id", SortOrder.Descending) };
        var sql = generator.GenerateSearchQuery(parameters, page, sort).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [TenantId], [record_code] [Code], [Id] from [Keyed] order by [Id] desc, [TenantId], [record_code] offset 0 rows fetch first 10 rows only;"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndNullElement_MatchesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { null, "Bill", "Mac" }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] in (@p0_1,@p0_2) or [Name] is null);"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndOnlyNullElements_MatchesNull()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { null }) };
        var sql = generator.GenerateGetQuery(parameters).Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [SurLaTable] where ([Name] is null);"));
    }

    [Test]
    public void GenerateGetQuery_WithInOperation_AndNullElement_ParameterNamesMatchDynamicParameters()
    {
        var generator = new SqlGenerator<SurLaTableRecord>();
        var parameters = new[] { new FilterCriteria("Name", FilterOperation.In, new String?[] { "Bill", null, "Mac" }), new FilterCriteria("Name", FilterOperation.In, new String?[] { null }), new FilterCriteria("Id", 1) };
        var sql = generator.GenerateGetQuery(parameters);
        var bound = parameters.ToDynamicParameters().ParameterNames.ToList();
        var referenced = Regex.Matches(sql, @"@(p\d+(?:_\d+)?)\b").Select(t => t.Groups[1].Value).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(bound, Is.EqualTo(new[] { "p0_0", "p0_2", "p2" }));
            Assert.That(referenced, Is.EqualTo(bound));
        });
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

    [Table("QuotedColumn")]
    public class QuotedColumnRecord
    {
        [Column("odd]name")]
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

        Assert.That(sql, Does.Contain("where ([Id] != @p0)"));
    }
}
