using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using Annotations = System.ComponentModel.DataAnnotations;
using ComponentModel = System.ComponentModel;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Schema;

public class RecordSchemaWriteTests
{
    [Test]
    public void InsertableProperties_WithoutEditableAttributes_IncludeTemporalAndCollectionProperties()
    {
        var names = RecordSchema<OrderRecord>.Default.InsertableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id", "Name", "DueOn", "ShippedOn", "CutoffAt", "AccessRoleIds", "CreationMoment", "RevisionMoment", "SearchText" }));
    }

    [Test]
    public void UpdatableProperties_WithoutEditableAttributes_IncludeTemporalAndCollectionProperties()
    {
        var names = RecordSchema<OrderRecord>.Default.UpdatableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Name", "DueOn", "ShippedOn", "CutoffAt", "AccessRoleIds", "RevisionMoment", "ArchivedAt", "SearchText" }));
    }

    [Test]
    public void SelectableProperties_IncludeTemporalAndCollectionProperties()
    {
        var names = RecordSchema<OrderRecord>.Default.SelectableProperties.Select(t => t.Name);

        Assert.That(names, Is.EqualTo(new[] { "Id", "Name", "DueOn", "ShippedOn", "CutoffAt", "AccessRoleIds", "CreationMoment", "RevisionMoment", "ArchivedAt", "Summary" }));
    }

    [Test]
    public void GetParameterName_WithPropertyNameNaming_IsPropertyName()
    {
        var schema = RecordSchema<OrderRecord>.Default;

        Assert.That(schema.GetParameterName(schema.GetProperty("SearchText"), ParameterNaming.PropertyName), Is.EqualTo("SearchText"));
    }

    [Test]
    public void GetParameterName_WithOrdinalNaming_IsPositionAmongMappedProperties()
    {
        var schema = RecordSchema<OrderRecord>.Default;

        Assert.Multiple(() =>
        {
            Assert.That(schema.GetParameterName(schema.GetProperty("Id"), ParameterNaming.Ordinal), Is.EqualTo("c0"));
            Assert.That(schema.GetParameterName(schema.GetProperty("ArchivedAt"), ParameterNaming.Ordinal), Is.EqualTo("c8"));
            Assert.That(schema.GetParameterName(schema.GetProperty("SearchText"), ParameterNaming.Ordinal), Is.EqualTo("c10"));
        });
    }

    [Test]
    public void GetParameterName_WithOrdinalNamingAndUnmappedProperty_Throws()
    {
        var property = typeof(OrderRecord).GetProperty(nameof(OrderRecord.Scratch));

        Assert.That(property, Is.Not.Null);
        Assert.Throws<ArgumentException>(() => RecordSchema<OrderRecord>.Default.GetParameterName(property ?? throw new InvalidOperationException(), ParameterNaming.Ordinal));
    }

    [Test]
    public void InsertableProperties_IncludeKey()
    {
        Assert.That(RecordSchema<OrderRecord>.Default.InsertableProperties.Select(t => t.Name), Does.Contain("Id"));
    }

    [Test]
    public void UpdatableProperties_ExcludeKey()
    {
        Assert.That(RecordSchema<OrderRecord>.Default.UpdatableProperties.Select(t => t.Name), Does.Not.Contain("Id"));
    }

    [Test]
    public void UpdatableProperties_ExcludeImplicitIdKey()
    {
        Assert.That(RecordSchema<ImplicitKeyRecord>.Default.UpdatableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name" }));
    }

    [Test]
    public void UpdatableProperties_ExcludeEveryCompositeKeyProperty()
    {
        Assert.That(RecordSchema<CompositeKeyRecord>.Default.UpdatableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Quantity" }));
    }

    [Test]
    public void WritableProperties_HonourDataAnnotationsAndComponentModelAttributes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<ForeignAttributeRecord>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Editable", "Writable" }));
            Assert.That(RecordSchema<ForeignAttributeRecord>.Default.UpdatableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Editable", "Writable" }));
        });
    }

    [Test]
    public void WritableProperties_ExcludeReadOnlyTrueAndEditableFalse()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<OwnAttributeRecord>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Editable", "Writable" }));
            Assert.That(RecordSchema<OwnAttributeRecord>.Default.UpdatableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Editable", "Writable" }));
        });
    }

    public class ImplicitKeyRecord
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class CompositeKeyRecord
    {
        [Key]
        public Guid OrderId { get; set; }

        [Key]
        public Int32 Line { get; set; }

        public Int32 Quantity { get; set; }
    }

    public class OwnAttributeRecord
    {
        [Required]
        public Int32 Id { get; set; }

        [ReadOnly(true)]
        public String? Computed { get; set; }

        [Editable(false)]
        public String? Locked { get; set; }

        [Editable(true)]
        public String? Editable { get; set; }

        [ReadOnly(false)]
        public String? Writable { get; set; }
    }

    public class ForeignAttributeRecord
    {
        [Annotations.Required]
        public Int32 Id { get; set; }

        [ComponentModel.ReadOnly(true)]
        public String? Computed { get; set; }

        [Annotations.Editable(false)]
        public String? Locked { get; set; }

        [Annotations.Editable(true)]
        public String? Editable { get; set; }

        [ComponentModel.ReadOnly(false)]
        public String? Writable { get; set; }
    }
}
