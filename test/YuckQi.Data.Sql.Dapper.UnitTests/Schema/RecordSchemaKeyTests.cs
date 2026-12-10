using System.Reflection;
using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Entities.Abstract;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using Annotations = System.ComponentModel.DataAnnotations;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Schema;

public class RecordSchemaKeyTests
{
    [Test]
    public void Default_IsSharedPerRecordType()
    {
        var first = RecordSchema<OrderRecord>.Default;
        var second = RecordSchema<OrderRecord>.Default;

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.SameAs(second));
            Assert.That(RecordSchema<OrderRecord>.Default.TableName, Is.EqualTo("orders"));
            Assert.That(RecordSchema<GuidEntity>.Default.TableName, Is.EqualTo(nameof(GuidEntity)));
        });
    }

    [Test]
    public void GeneratedKeyProperty_WithInt16Int32OrInt64Key_IsKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<Int16KeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
            Assert.That(RecordSchema<Int32KeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
            Assert.That(RecordSchema<Int64KeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
            Assert.That(RecordSchema<NullableInt32KeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
        });
    }

    [Test]
    public void GeneratedKeyProperty_WithByteKey_IsNull()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(RecordSchema<IntegerKeyRecord<Byte>>.Default.GeneratedKeyProperty, Is.Null);
            Assert.That(RecordSchema<IntegerKeyRecord<SByte>>.Default.GeneratedKeyProperty, Is.Null);
            Assert.That(RecordSchema<IntegerKeyRecord<Byte>>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Name" }));
        }
    }

    [TestCase(typeof(RecordSchema<IntegerKeyRecord<UInt16>>))]
    [TestCase(typeof(RecordSchema<IntegerKeyRecord<UInt32>>))]
    [TestCase(typeof(RecordSchema<IntegerKeyRecord<UInt64>>))]
    [TestCase(typeof(RecordSchema<IntegerKeyRecord<UInt64?>>))]
    public void GeneratedKeyProperty_WithUnsignedKey_IsKey(Type schemaType)
    {
        var schema = schemaType.GetProperty("Default")?.GetValue(null);
        var key = schemaType.GetProperty("GeneratedKeyProperty")?.GetValue(schema) as PropertyInfo;

        Assert.That(key?.Name, Is.EqualTo("Id"));
    }

    [Test]
    public void GeneratedKeyProperty_WithRequiredIntegerKey_IsNull()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<RequiredKeyRecord>.Default.GeneratedKeyProperty, Is.Null);
            Assert.That(RecordSchema<AnnotatedRequiredKeyRecord>.Default.GeneratedKeyProperty, Is.Null);
        });
    }

    [Test]
    public void GeneratedKeyProperty_WithGuidKey_IsNull()
    {
        Assert.That(RecordSchema<OrderRecord>.Default.GeneratedKeyProperty, Is.Null);
    }

    [Test]
    public void GeneratedKeyProperty_WithKeyExcludedFromInsert_IsKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<IgnoreInsertKeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
            Assert.That(RecordSchema<ReadOnlyKeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
        });
    }

    [Test]
    public void GeneratedKeyProperty_WithValueObjectWrappingInteger_IsKey()
    {
        Assert.That(RecordSchema<WrappedKeyRecord>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
    }

    [Test]
    public void GeneratedKeyProperty_WithIdentifierExposingHasValue_IsKey()
    {
        Assert.That(RecordSchema<IntegerKeyRecord<NumberKey>>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Id"));
    }

    [Test]
    public void GeneratedKeyProperty_WithCompositeKey_IsNull()
    {
        Assert.That(RecordSchema<CompositeIntegerKeyRecord>.Default.GeneratedKeyProperty, Is.Null);
    }

    [Test]
    public void InsertableProperties_ExcludeGeneratedKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<Int32KeyRecord>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name" }));
            Assert.That(RecordSchema<RequiredKeyRecord>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Name" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndNoDeclaredKey_IsIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<GuidEntity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier" }));
            Assert.That(RecordSchema<GuidEntity>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name", "Identifier" }));
            Assert.That(RecordSchema<GuidEntity>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name", "Identifier" }));
            Assert.That(RecordSchema<GuidEntity>.Default.UpdatableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name" }));
            Assert.That(RecordSchema<GuidEntity>.Default.GeneratedKeyProperty, Is.Null);
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndIntegerIdentifier_GeneratesIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<Int32Entity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier" }));
            Assert.That(RecordSchema<Int32Entity>.Default.GeneratedKeyProperty?.Name, Is.EqualTo("Identifier"));
            Assert.That(RecordSchema<Int32Entity>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordMarkedRequired_InsertsIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<RequiredInt32Entity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier" }));
            Assert.That(RecordSchema<RequiredInt32Entity>.Default.GeneratedKeyProperty, Is.Null);
            Assert.That(RecordSchema<RequiredInt32Entity>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name", "Identifier" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndIdProperty_DoesNotMapIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<IdEntity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id" }));
            Assert.That(RecordSchema<IdEntity>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Name" }));
            Assert.That(RecordSchema<IdEntity>.Default.InsertableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Id", "Name" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndKeyAttribute_DoesNotMapIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<KeyedEntity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Code" }));
            Assert.That(RecordSchema<KeyedEntity>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Code", "Name" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndNotMappedId_UsesIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<NotMappedIdEntity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier" }));
            Assert.That(RecordSchema<NotMappedIdEntity>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name", "Identifier" }));
        });
    }

    [Test]
    public void KeyProperties_WithEntityAsRecordAndComputedId_UsesIdentifier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<ComputedIdEntity>.Default.KeyProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier" }));
            Assert.That(RecordSchema<ComputedIdEntity>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Name", "Identifier" }));
        });
    }

    [Test]
    public void KeyProperties_WithNonEntityRecordWithIdentifierProperty_DoesNotTreatItAsKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecordSchema<IdentifierPropertyRecord>.Default.KeyProperties, Is.Empty);
            Assert.That(RecordSchema<IdentifierPropertyRecord>.Default.SelectableProperties.Select(t => t.Name), Is.EqualTo(new[] { "Identifier", "Name" }));
        });
    }

    public class IntegerKeyRecord<TKey>
    {
        public TKey? Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class Int16KeyRecord
    {
        public Int16 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class Int32KeyRecord
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class Int64KeyRecord
    {
        public Int64 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class NullableInt32KeyRecord
    {
        public Int32? Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class RequiredKeyRecord
    {
        [Required]
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class AnnotatedRequiredKeyRecord
    {
        [Annotations.Required]
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class IgnoreInsertKeyRecord
    {
        [IgnoreInsert]
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class ReadOnlyKeyRecord
    {
        [ReadOnly(true)]
        public String Id { get; set; } = String.Empty;

        public String Name { get; set; } = String.Empty;
    }

    public class WrappedKeyRecord
    {
        public CounterKey Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public readonly record struct CounterKey(Int32 Value);

    public readonly record struct NumberKey(Int32 Number) : IIdentifier
    {
        public Boolean HasValue => Number > 0;
    }

    public class CompositeIntegerKeyRecord
    {
        [Key]
        public Int32 TenantId { get; set; }

        [Key]
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public record GuidEntity : DomainEntityBase<Guid>
    {
        public String Name { get; set; } = String.Empty;
    }

    public record Int32Entity : DomainEntityBase<Int32>
    {
        public String Name { get; set; } = String.Empty;
    }

    [Required]
    public record RequiredInt32Entity : DomainEntityBase<Int32>
    {
        public String Name { get; set; } = String.Empty;
    }

    public record IdEntity : DomainEntityBase<Guid>
    {
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public record KeyedEntity : DomainEntityBase<Guid>
    {
        [Key]
        public String Code { get; set; } = String.Empty;

        public String Name { get; set; } = String.Empty;
    }

    public record NotMappedIdEntity : DomainEntityBase<Guid>
    {
        [NotMapped]
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public record ComputedIdEntity : DomainEntityBase<Guid>
    {
        public Guid Id => Identifier;

        public String Name { get; set; } = String.Empty;
    }

    public class IdentifierPropertyRecord
    {
        public Guid Identifier { get; set; }

        public String Name { get; set; } = String.Empty;
    }
}
