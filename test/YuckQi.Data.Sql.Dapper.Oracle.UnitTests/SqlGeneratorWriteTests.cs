using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.Oracle.UnitTests;

public class SqlGeneratorWriteTests
{
    [Test]
    public void GenerateGetByKeyQuery_SelectsEveryMappedColumnAndFiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\", \"DueOn\", \"ShippedOn\", \"CutoffAt\", \"AccessRoleIds\", \"created_at\" \"CreationMoment\", \"RevisionMoment\", \"ArchivedAt\", \"Summary\" from \"sales\".\"orders\" where (\"Id\" = :c0)"));
    }

    [Test]
    public void GenerateInsertCommand_InsertsEveryInsertableColumn()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"sales\".\"orders\" (\"Id\", \"Name\", \"DueOn\", \"ShippedOn\", \"CutoffAt\", \"AccessRoleIds\", \"created_at\", \"RevisionMoment\", \"SearchText\") values (:c0, :c1, :c2, :c3, :c4, :c5, :c6, :c7, :c10)"));
    }

    [Test]
    public void GenerateUpdateCommand_SetsEveryUpdatableColumnAndFiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update \"sales\".\"orders\" set \"Name\" = :c1, \"DueOn\" = :c2, \"ShippedOn\" = :c3, \"CutoffAt\" = :c4, \"AccessRoleIds\" = :c5, \"RevisionMoment\" = :c7, \"ArchivedAt\" = :c8, \"SearchText\" = :c10 where (\"Id\" = :c0)"));
    }

    [Test]
    public void GenerateDeleteCommand_FiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateDeleteCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("delete from \"sales\".\"orders\" where (\"Id\" = :c0)"));
    }

    [Test]
    public void GenerateInsertCommand_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateInsertCommand();

        Assert.That(sql, Does.Contain("\"DueOn\"").And.Contain("\"ShippedOn\"").And.Contain("\"CutoffAt\"").And.Contain("\"AccessRoleIds\""));
    }

    [Test]
    public void GenerateUpdateCommand_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateUpdateCommand();

        Assert.That(sql, Does.Contain("\"DueOn\" = :c2").And.Contain("\"ShippedOn\" = :c3").And.Contain("\"CutoffAt\" = :c4").And.Contain("\"AccessRoleIds\" = :c5"));
    }

    [Test]
    public void GenerateGetByKeyQuery_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateGetByKeyQuery();

        Assert.That(sql, Does.Contain("\"DueOn\"").And.Contain("\"ShippedOn\"").And.Contain("\"CutoffAt\"").And.Contain("\"AccessRoleIds\""));
    }

    [Test]
    public void GenerateInsertCommand_HonoursIgnoreInsertReadOnlyAndNotMapped()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateInsertCommand();

        Assert.That(sql, Does.Not.Contain("ArchivedAt").And.Not.Contain("Summary").And.Not.Contain("Scratch"));
    }

    [Test]
    public void GenerateUpdateCommand_HonoursIgnoreUpdateReadOnlyNotMappedAndKey()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateUpdateCommand();

        Assert.Multiple(() =>
        {
            Assert.That(sql, Does.Not.Contain("created_at").And.Not.Contain("Summary").And.Not.Contain("Scratch"));
            Assert.That(sql, Does.Not.Contain("\"Id\" = :c0,"));
        });
    }

    [Test]
    public void GenerateGetByKeyQuery_HonoursIgnoreSelectAndNotMapped()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateGetByKeyQuery();

        Assert.That(sql, Does.Not.Contain("SearchText").And.Not.Contain("Scratch"));
    }

    [Test]
    public void GenerateDeleteCommand_WithCompositeKey_FiltersByEveryKeyColumn()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateDeleteCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("delete from \"Keyed\" where (\"TenantId\" = :c0) and (\"record_code\" = :c1)"));
    }

    [Test]
    public void GenerateUpdateCommand_WithCompositeKey_SetsOnlyNonKeyColumns()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update \"Keyed\" set \"Id\" = :c2 where (\"TenantId\" = :c0) and (\"record_code\" = :c1)"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithCompositeKey_FiltersByEveryKeyColumn()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"TenantId\", \"record_code\" \"Code\", \"Id\" from \"Keyed\" where (\"TenantId\" = :c0) and (\"record_code\" = :c1)"));
    }

    [Test]
    public void GenerateInsertCommand_WithCompositeKey_InsertsKeyColumns()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"Keyed\" (\"TenantId\", \"record_code\", \"Id\") values (:c0, :c1, :c2)"));
    }

    [Test]
    public void GenerateUpdateCommand_WithImplicitIdKey_FiltersById()
    {
        var generator = new SqlGenerator<ImplicitKeyWriteRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update \"ImplicitKey\" set \"Name\" = :c1 where (\"Id\" = :c0)"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithoutKey_ThrowsInvalidOperationException()
    {
        var generator = new SqlGenerator<KeylessWriteRecord>();

        var exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateGetByKeyQuery());

        Assert.That(exception?.Message, Does.Contain("has no key property"));
    }

    [Test]
    public void GenerateUpdateCommand_WithoutKey_ThrowsInvalidOperationException()
    {
        var generator = new SqlGenerator<KeylessWriteRecord>();

        var exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateUpdateCommand());

        Assert.That(exception?.Message, Does.Contain("has no key property"));
    }

    [Test]
    public void GenerateDeleteCommand_WithoutKey_ThrowsInvalidOperationException()
    {
        var generator = new SqlGenerator<KeylessWriteRecord>();

        var exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateDeleteCommand());

        Assert.That(exception?.Message, Does.Contain("has no key property"));
    }

    [Test]
    public void GenerateUpdateCommand_WithOnlyKeyColumns_ThrowsInvalidOperationException()
    {
        var generator = new SqlGenerator<KeyOnlyWriteRecord>();

        Assert.Throws<InvalidOperationException>(() => generator.GenerateUpdateCommand());
    }

    [Test]
    public void GenerateInsertCommand_WithNoInsertableColumns_ThrowsInvalidOperationException()
    {
        var generator = new SqlGenerator<ReadOnlyWriteRecord>();

        Assert.Throws<InvalidOperationException>(() => generator.GenerateInsertCommand());
    }

    [Test]
    public void GenerateGetByKeyQuery_WithFoldedCasing_FoldsIdentifiersAndKeepsAliases()
    {
        var generator = new SqlGenerator<OrderRecord>(IdentifierCasing.Fold);
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"ID\", \"NAME\", \"DUEON\", \"SHIPPEDON\", \"CUTOFFAT\", \"ACCESSROLEIDS\", \"CREATED_AT\" \"CreationMoment\", \"REVISIONMOMENT\", \"ARCHIVEDAT\", \"SUMMARY\" from \"SALES\".\"ORDERS\" where (\"ID\" = :c0)"));
    }

    [Test]
    public void GenerateInsertCommand_WithFoldedCasing_FoldsIdentifiers()
    {
        var generator = new SqlGenerator<OrderRecord>(IdentifierCasing.Fold);
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"SALES\".\"ORDERS\" (\"ID\", \"NAME\", \"DUEON\", \"SHIPPEDON\", \"CUTOFFAT\", \"ACCESSROLEIDS\", \"CREATED_AT\", \"REVISIONMOMENT\", \"SEARCHTEXT\") values (:c0, :c1, :c2, :c3, :c4, :c5, :c6, :c7, :c10)"));
    }

    [Test]
    public void GenerateUpdateCommand_WithFoldedCasing_FoldsIdentifiers()
    {
        var generator = new SqlGenerator<OrderRecord>(IdentifierCasing.Fold);
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update \"SALES\".\"ORDERS\" set \"NAME\" = :c1, \"DUEON\" = :c2, \"SHIPPEDON\" = :c3, \"CUTOFFAT\" = :c4, \"ACCESSROLEIDS\" = :c5, \"REVISIONMOMENT\" = :c7, \"ARCHIVEDAT\" = :c8, \"SEARCHTEXT\" = :c10 where (\"ID\" = :c0)"));
    }

    [Test]
    public void GenerateDeleteCommand_WithFoldedCasing_FoldsIdentifiers()
    {
        var generator = new SqlGenerator<OrderRecord>(IdentifierCasing.Fold);
        var sql = generator.GenerateDeleteCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("delete from \"SALES\".\"ORDERS\" where (\"ID\" = :c0)"));
    }

    [Test]
    public void GeneratedStatements_DoNotEndWithSemicolon()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var statements = new[] { generator.GenerateGetByKeyQuery(), generator.GenerateInsertCommand(), generator.GenerateUpdateCommand(), generator.GenerateDeleteCommand() };

        Assert.That(statements, Has.None.EndsWith(";"));
    }

    [Test]
    public void DbTypeMap_IsSharedAcrossInstances()
    {
        var first = new SqlGenerator<OrderRecord>();
        var second = new SqlGenerator<OrderRecord>();

        Assert.That(second.DbTypeMap, Is.SameAs(first.DbTypeMap));
    }

    [Test]
    public void AffectedRowsRetrieval_IsCommandResult()
    {
        Assert.That(new SqlGenerator<OrderRecord>().AffectedRowsRetrieval, Is.EqualTo(AffectedRowsRetrieval.CommandResult));
    }

    [Test]
    public void ParameterLimit_IsNull()
    {
        Assert.That(new SqlGenerator<OrderRecord>().ParameterLimit, Is.Null);
    }

    [Test]
    public void GeneratedKeyRetrieval_IsOutputParameter()
    {
        Assert.That(new SqlGenerator<OrderRecord>().GeneratedKeyRetrieval, Is.EqualTo(GeneratedKeyRetrieval.OutputParameter));
    }

    [Test]
    public void ParameterNaming_IsOrdinal()
    {
        Assert.That(new SqlGenerator<OrderRecord>().ParameterNaming, Is.EqualTo(ParameterNaming.Ordinal));
    }

    [Test]
    public void GenerateInsertCommand_WithReservedWordProperties_BindsOrdinalNames()
    {
        var sql = new SqlGenerator<ReservedWordWriteRecord>().GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"ReservedWordWriteRecord\" (\"Comment\", \"Date\", \"Level\") values (:c1, :c2, :c3) returning \"Id\" into :c0"));
    }

    [Test]
    public void GenerateUpdateCommand_WithReservedWordProperties_BindsOrdinalNames()
    {
        var sql = new SqlGenerator<ReservedWordWriteRecord>().GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update \"ReservedWordWriteRecord\" set \"Comment\" = :c1, \"Date\" = :c2, \"Level\" = :c3 where (\"Id\" = :c0)"));
    }

    [Test]
    public void GenerateInsertCommand_WithIntegerKey_OmitsKeyAndReturnsGeneratedValue()
    {
        var generator = new SqlGenerator<ImplicitKeyWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"ImplicitKey\" (\"Name\") values (:c1) returning \"Id\" into :c0"));
    }

    [Test]
    public void GenerateInsertCommand_WithRequiredIntegerKey_InsertsKey()
    {
        var generator = new SqlGenerator<ProvidedKeyWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"ProvidedKey\" (\"Id\", \"Name\") values (:c0, :c1)"));
    }

    [Test]
    public void GenerateInsertCommand_WithIgnoreInsertKey_OmitsKeyAndReturnsGeneratedValue()
    {
        var generator = new SqlGenerator<GeneratedGuidWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"GeneratedGuid\" (\"Name\") values (:c1) returning \"Id\" into :c0"));
    }

    [Test]
    public void GenerateInsertCommand_WithEntityAsRecord_UsesIdentifierAsGeneratedKey()
    {
        var generator = new SqlGenerator<WidgetEntity>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into \"Widgets\" (\"Name\") values (:c0) returning \"Identifier\" into :c1"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithEntityAsRecord_FiltersByIdentifier()
    {
        var generator = new SqlGenerator<WidgetEntity>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Name\", \"Identifier\" from \"Widgets\" where (\"Identifier\" = :c1)"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithEntityAsRecordAndIdProperty_DoesNotSelectIdentifier()
    {
        var generator = new SqlGenerator<GadgetEntity>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select \"Id\", \"Name\" from \"Gadgets\" where (\"Id\" = :c0)"));
    }

    [Table("Keyed")]
    public class KeyedWriteRecord
    {
        [Key]
        public Int32 TenantId { get; set; }

        [Key]
        [Column("record_code")]
        public String Code { get; set; } = String.Empty;

        public Int32 Id { get; set; }
    }

    [Table("ImplicitKey")]
    public class ImplicitKeyWriteRecord
    {
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Table("Keyless")]
    public class KeylessWriteRecord
    {
        public String Name { get; set; } = String.Empty;
    }

    [Table("KeyOnly")]
    public class KeyOnlyWriteRecord
    {
        [Key]
        public Int32 TenantId { get; set; }

        [Key]
        public Int32 Id { get; set; }
    }

    [Table("ReadOnly")]
    public class ReadOnlyWriteRecord
    {
        [IgnoreInsert]
        public Int32 Id { get; set; }

        [ReadOnly(true)]
        public String Name { get; set; } = String.Empty;
    }

    [Table("ProvidedKey")]
    public class ProvidedKeyWriteRecord
    {
        [Required]
        public Int32 Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Table("GeneratedGuid")]
    public class GeneratedGuidWriteRecord
    {
        [IgnoreInsert]
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    [Table("Widgets")]
    public record WidgetEntity : DomainEntityBase<Int32>
    {
        public String Name { get; set; } = String.Empty;
    }

    [Table("Gadgets")]
    public record GadgetEntity : DomainEntityBase<Guid>
    {
        public Guid Id { get; set; }

        public String Name { get; set; } = String.Empty;
    }

    public class ReservedWordWriteRecord
    {
        public Int32 Id { get; set; }

        public String Comment { get; set; } = String.Empty;

        public DateTime Date { get; set; }

        public Int32 Level { get; set; }
    }
}
