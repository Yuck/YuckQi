using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using Annotations = System.ComponentModel.DataAnnotations.Schema;
using DataAnnotations = System.ComponentModel.DataAnnotations;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Schema;

public class RecordSchemaTests
{
    [Test]
    public void GetColumnName_WithPropertyName_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("Name"), Is.EqualTo("Name"));
    }

    [Test]
    public void GetColumnName_WithColumnMappedPropertyName_ReturnsColumnName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("DisplayName"), Is.EqualTo("display_name"));
    }

    [Test]
    public void GetColumnName_WithDataAnnotationsColumnMappedPropertyName_ReturnsColumnName()
    {
        Assert.That(RecordSchema<AnnotatedRecord>.Default.GetColumnName("DisplayName"), Is.EqualTo("display_name"));
    }

    [Test]
    public void Default_WithOverriddenProperties_HonoursInheritedAttributes()
    {
        var schema = RecordSchema<OverridingRecord>.Default;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(schema.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { nameof(OverridingRecord.Code) }));
            Assert.That(schema.GetColumnName("Name"), Is.EqualTo("full_name"));
            Assert.That(schema.SelectableProperties.Select(t => t.Name), Is.EquivalentTo(new[] { nameof(OverridingRecord.Code), nameof(OverridingRecord.Name) }));
        }
    }

    [Test]
    public void GetColumnName_WithBlankColumnName_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("Blank"), Is.EqualTo("Blank"));
    }

    [Test]
    public void GetColumnName_WithDifferentlyCasedPropertyName_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("name"), Is.EqualTo("Name"));
    }

    [Test]
    public void GetColumnName_WithIgnoreSelectPropertyName_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("Notes"), Is.EqualTo("Notes"));
    }

    [Test]
    public void GetColumnName_WithGetOnlyAutoPropertyName_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("Code"), Is.EqualTo("Code"));
    }

    [Test]
    public void GetColumnName_WithColumnName_ReturnsColumnName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("display_name"), Is.EqualTo("display_name"));
    }

    [Test]
    public void GetColumnName_WithDifferentlyCasedColumnName_ReturnsColumnName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetColumnName("DISPLAY_NAME"), Is.EqualTo("display_name"));
    }

    [Test]
    public void GetProperty_WithColumnName_ReturnsMappedProperty()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.GetProperty("display_name").Name, Is.EqualTo(nameof(ResolvableRecord.DisplayName)));
    }

    [Test]
    public void GetColumnName_WithNameOfPropertyAndOfAnotherPropertysColumn_PrefersProperty()
    {
        Assert.That(RecordSchema<OverlappingNamesRecord>.Default.GetColumnName("Name"), Is.EqualTo("full_name"));
    }

    [Test]
    public void GetColumnName_WithPrimaryConstructorProperty_ReturnsPropertyName()
    {
        Assert.That(RecordSchema<PrimaryConstructorRecord>.Default.GetColumnName("Id"), Is.EqualTo("Id"));
    }

    [Test]
    public void SelectableProperties_IncludesConstructorBoundGetOnlyProperties()
    {
        var names = RecordSchema<PrimaryConstructorRecord>.Default.SelectableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id", "Name" }));
    }

    [Test]
    public void SelectableProperties_IncludesFieldBackedConstructorBoundProperties()
    {
        var names = RecordSchema<FieldBackedRecord>.Default.SelectableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id" }));
    }

    [Test]
    public void TableName_WithDapperAndDataAnnotationsTableAttributes_PrefersDapperAttribute()
    {
        Assert.That(RecordSchema<DoublyAnnotatedRecord>.Default.TableName, Is.EqualTo("dapper_table"));
    }

    [Test]
    public void SchemaName_WithDapperAndDataAnnotationsTableAttributes_PrefersDapperAttribute()
    {
        Assert.That(RecordSchema<DoublyAnnotatedRecord>.Default.SchemaName, Is.Null);
    }

    [Test]
    public void GetColumnName_WithDapperAndDataAnnotationsColumnAttributes_PrefersDapperAttribute()
    {
        Assert.That(RecordSchema<DoublyAnnotatedRecord>.Default.GetColumnName("Name"), Is.EqualTo("dapper_column"));
    }

    [Test]
    public void GetColumnName_WithUnknownName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName("Name]; drop table [Resolvable]; --"); });
    }

    [Test]
    public void GetColumnName_WithEmptyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName(String.Empty); });
    }

    [Test]
    public void GetColumnName_WithStaticPropertyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName(nameof(ResolvableRecord.Shared)); });
    }

    [Test]
    public void GetColumnName_WithIndexerName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName("Item"); });
    }

    [Test]
    public void GetColumnName_WithComputedPropertyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName(nameof(ResolvableRecord.Display)); });
    }

    [Test]
    public void GetColumnName_WithNotMappedPropertyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName(nameof(ResolvableRecord.Ignored)); });
    }

    [Test]
    public void GetColumnName_WithDataAnnotationsNotMappedPropertyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<ResolvableRecord>.Default.GetColumnName(nameof(ResolvableRecord.AlsoIgnored)); });
    }

    [Test]
    public void GetColumnName_WithExactCaseOfCaseVariantProperties_ReturnsExactProperty()
    {
        Assert.That(RecordSchema<CaseVariantRecord>.Default.GetColumnName("URL"), Is.EqualTo("URL"));
    }

    [Test]
    public void GetColumnName_WithAmbiguousCaseOfCaseVariantProperties_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => { _ = RecordSchema<CaseVariantRecord>.Default.GetColumnName("url"); });
    }

    [Test]
    public void SelectableProperties_ExcludesUnmappedAndIgnoreSelectProperties()
    {
        var names = RecordSchema<ResolvableRecord>.Default.SelectableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id", "Name", "DisplayName", "Blank", "Code" }));
    }

    [Test]
    public void SelectableProperties_IncludesCollectionProperties()
    {
        var names = RecordSchema<CollectionRecord>.Default.SelectableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id", "AccessRoleIds" }));
    }

    [Test]
    public void TableName_WithDapperTableAttribute_ReturnsAttributeName()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.TableName, Is.EqualTo("Resolvable"));
    }

    [Test]
    public void TableName_WithDataAnnotationsTableAttribute_ReturnsAttributeName()
    {
        Assert.That(RecordSchema<AnnotatedRecord>.Default.TableName, Is.EqualTo("customers"));
    }

    [Test]
    public void TableName_WithoutTableAttribute_ReturnsTypeName()
    {
        Assert.That(RecordSchema<CaseVariantRecord>.Default.TableName, Is.EqualTo(nameof(CaseVariantRecord)));
    }

    [Test]
    public void KeyProperties_WithoutKeyAttribute_ReturnsIdProperty()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id" }));
    }

    [Test]
    public void KeyProperties_WithDapperKeyAttributes_ReturnsKeyedPropertiesInsteadOfId()
    {
        Assert.That(RecordSchema<KeyedRecord>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "TenantId", "Code" }));
    }

    [Test]
    public void KeyProperties_WithDataAnnotationsKeyAttribute_ReturnsKeyedProperty()
    {
        Assert.That(RecordSchema<AnnotatedKeyRecord>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Number" }));
    }

    [Test]
    public void KeyProperties_WithoutKeyAttributeOrId_IsEmpty()
    {
        Assert.That(RecordSchema<OverlappingNamesRecord>.Default.KeyProperties, Is.Empty);
    }

    [Test]
    public void SchemaName_WithDapperTableAttributeSchema_ReturnsSchema()
    {
        Assert.That(RecordSchema<DapperSchemaRecord>.Default.SchemaName, Is.EqualTo("audit"));
    }

    [Test]
    public void SchemaName_WithDataAnnotationsTableAttributeSchema_ReturnsSchema()
    {
        Assert.That(RecordSchema<AnnotatedRecord>.Default.SchemaName, Is.EqualTo("sales"));
    }

    [Test]
    public void SchemaName_WithoutSchema_IsNull()
    {
        Assert.That(RecordSchema<ResolvableRecord>.Default.SchemaName, Is.Null);
    }

    [Table("Resolvable")]
    public class ResolvableRecord(String code)
    {
        public static String Shared { get; set; } = String.Empty;

        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;

        [Column("display_name")]
        public String DisplayName { get; set; } = String.Empty;

        [Column(" ")]
        public String Blank { get; set; } = String.Empty;

        [IgnoreSelect]
        public String Notes { get; set; } = String.Empty;

        public String Code { get; } = code;

        public String Display => $"{Code}: {Name}";

        [NotMapped]
        public String Ignored { get; set; } = String.Empty;

        [Annotations.NotMapped]
        public String AlsoIgnored { get; set; } = String.Empty;

        public String this[Int32 index] => Name;
    }

    [Annotations.Table("customers", Schema = "sales")]
    public class AnnotatedRecord
    {
        public Int32 Id { get; set; }

        [Annotations.Column("display_name")]
        public String DisplayName { get; set; } = String.Empty;
    }

    [Table("Audited", Schema = "audit")]
    public class DapperSchemaRecord
    {
        public Int32 Id { get; set; }
    }

    public class CollectionRecord
    {
        public Int32 Id { get; set; }

        public IReadOnlyList<Guid> AccessRoleIds { get; set; } = [];
    }

    public class OverlappingNamesRecord
    {
        [Column("full_name")]
        public String Name { get; set; } = String.Empty;

        [Column("Name")]
        public String Nickname { get; set; } = String.Empty;
    }

    public class PrimaryConstructorRecord(Int32 id, String name)
    {
        public Int32 Id => id;

        public String Name => name;

        public String Display => $"{id}: {name}";
    }

    public class FieldBackedRecord
    {
        private readonly Int32 _identifier;

        public FieldBackedRecord(Int32 id)
        {
            _identifier = id;
        }

        public Int32 Id => _identifier;

        public Int32 Doubled => _identifier * 2;
    }

    [Table("dapper_table")]
    [Annotations.Table("annotations_table", Schema = "annotations")]
    public class DoublyAnnotatedRecord
    {
        [Column("dapper_column")]
        [Annotations.Column("annotations_column")]
        public String Name { get; set; } = String.Empty;
    }

    public class CaseVariantRecord
    {
        public String Url { get; set; } = String.Empty;

        public String URL { get; set; } = String.Empty;
    }

    public class KeyedRecord
    {
        [Key]
        public Int32 TenantId { get; set; }

        [Key]
        [Column("record_code")]
        public String Code { get; set; } = String.Empty;

        public Int32 Id { get; set; }
    }

    public class AnnotatedKeyRecord
    {
        public Int32 Id { get; set; }

        [DataAnnotations.Key]
        public Int32 Number { get; set; }
    }

    [TestCase("Id", false)]
    [TestCase("Age", true)]
    [TestCase("Count", false)]
    [TestCase("Name", false)]
    [TestCase("Nickname", true)]
    [TestCase("Code", false)]
    [TestCase("Reference", false)]
    [TestCase("Legacy", true)]
    public void IsNullable_FollowsKeyRequiredAndDeclaredType(String name, Boolean expected)
    {
        var schema = RecordSchema<NullabilityRecord>.Default;

        Assert.That(schema.IsNullable(schema.GetProperty(name)), Is.EqualTo(expected));
    }

    public class NullabilityRecord
    {
        public String? Id { get; set; }

        public Int32? Age { get; set; }

        [Required]
        public String? Code { get; set; }

        public Int32 Count { get; set; }

#nullable disable
        public String Legacy { get; set; }
#nullable restore

        public String Name { get; set; } = String.Empty;

        public String? Nickname { get; set; }

        [DataAnnotations.Required]
        public String? Reference { get; set; }
    }

    public abstract class OverridableRecord
    {
        [Key]
        public abstract Guid Code { get; set; }

        [Column("full_name")]
        public virtual String Name { get; set; } = String.Empty;

        [NotMapped]
        public virtual String Display { get; set; } = String.Empty;
    }

    public class OverridingRecord : OverridableRecord
    {
        public override Guid Code { get; set; }

        public override String Name { get; set; } = String.Empty;

        public override String Display { get; set; } = String.Empty;
    }
}
