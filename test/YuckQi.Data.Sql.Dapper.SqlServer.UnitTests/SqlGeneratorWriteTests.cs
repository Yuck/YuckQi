using NUnit.Framework;
using YuckQi.Data.Sql.Dapper.Schema;
using YuckQi.Data.Sql.Dapper.Schema.Attributes;
using YuckQi.Data.Sql.Dapper.UnitTests.Models;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.SqlServer.UnitTests;

public class SqlGeneratorWriteTests
{
    [Test]
    public void GenerateGetByKeyQuery_SelectsEveryMappedColumnAndFiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name], [DueOn], [ShippedOn], [CutoffAt], [AccessRoleIds], [created_at] [CreationMoment], [RevisionMoment], [ArchivedAt], [Summary] from [sales].[orders] where ([Id] = @Id);"));
    }

    [Test]
    public void GenerateInsertCommand_InsertsEveryInsertableColumn()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into [sales].[orders] ([Id], [Name], [DueOn], [ShippedOn], [CutoffAt], [AccessRoleIds], [created_at], [RevisionMoment], [SearchText]) values (@Id, @Name, @DueOn, @ShippedOn, @CutoffAt, @AccessRoleIds, @CreationMoment, @RevisionMoment, @SearchText); select @@rowcount;"));
    }

    [Test]
    public void GenerateUpdateCommand_SetsEveryUpdatableColumnAndFiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update [sales].[orders] set [Name] = @Name, [DueOn] = @DueOn, [ShippedOn] = @ShippedOn, [CutoffAt] = @CutoffAt, [AccessRoleIds] = @AccessRoleIds, [RevisionMoment] = @RevisionMoment, [ArchivedAt] = @ArchivedAt, [SearchText] = @SearchText where ([Id] = @Id); select @@rowcount;"));
    }

    [Test]
    public void GenerateDeleteCommand_FiltersByKey()
    {
        var generator = new SqlGenerator<OrderRecord>();
        var sql = generator.GenerateDeleteCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("delete from [sales].[orders] where ([Id] = @Id); select @@rowcount;"));
    }

    [Test]
    public void GenerateInsertCommand_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateInsertCommand();

        Assert.That(sql, Does.Contain("[DueOn]").And.Contain("[ShippedOn]").And.Contain("[CutoffAt]").And.Contain("[AccessRoleIds]"));
    }

    [Test]
    public void GenerateUpdateCommand_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateUpdateCommand();

        Assert.That(sql, Does.Contain("[DueOn] = @DueOn").And.Contain("[ShippedOn] = @ShippedOn").And.Contain("[CutoffAt] = @CutoffAt").And.Contain("[AccessRoleIds] = @AccessRoleIds"));
    }

    [Test]
    public void GenerateGetByKeyQuery_IncludesTemporalAndCollectionColumnsWithoutAttributes()
    {
        var sql = new SqlGenerator<OrderRecord>().GenerateGetByKeyQuery();

        Assert.That(sql, Does.Contain("[DueOn]").And.Contain("[ShippedOn]").And.Contain("[CutoffAt]").And.Contain("[AccessRoleIds]"));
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
            Assert.That(sql, Does.Not.Contain("[Id] = @Id,"));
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

        Assert.That(sql, Is.EqualTo("delete from [Keyed] where ([TenantId] = @TenantId) and ([record_code] = @Code); select @@rowcount;"));
    }

    [Test]
    public void GenerateUpdateCommand_WithCompositeKey_SetsOnlyNonKeyColumns()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update [Keyed] set [Id] = @Id where ([TenantId] = @TenantId) and ([record_code] = @Code); select @@rowcount;"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithCompositeKey_FiltersByEveryKeyColumn()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [TenantId], [record_code] [Code], [Id] from [Keyed] where ([TenantId] = @TenantId) and ([record_code] = @Code);"));
    }

    [Test]
    public void GenerateInsertCommand_WithCompositeKey_InsertsKeyColumns()
    {
        var generator = new SqlGenerator<KeyedWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into [Keyed] ([TenantId], [record_code], [Id]) values (@TenantId, @Code, @Id); select @@rowcount;"));
    }

    [Test]
    public void GenerateUpdateCommand_WithImplicitIdKey_FiltersById()
    {
        var generator = new SqlGenerator<ImplicitKeyWriteRecord>();
        var sql = generator.GenerateUpdateCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("update [ImplicitKey] set [Name] = @Name where ([Id] = @Id); select @@rowcount;"));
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
    public void DbTypeMap_IsSharedAcrossInstances()
    {
        var first = new SqlGenerator<OrderRecord>();
        var second = new SqlGenerator<OrderRecord>();

        Assert.That(second.DbTypeMap, Is.SameAs(first.DbTypeMap));
    }

    [Test]
    public void AffectedRowsRetrieval_IsScalar()
    {
        Assert.That(new SqlGenerator<OrderRecord>().AffectedRowsRetrieval, Is.EqualTo(AffectedRowsRetrieval.Scalar));
    }

    [Test]
    public void GeneratedKeyRetrieval_IsScalar()
    {
        Assert.That(new SqlGenerator<OrderRecord>().GeneratedKeyRetrieval, Is.EqualTo(GeneratedKeyRetrieval.Scalar));
    }

    [Test]
    public void ParameterNaming_IsPropertyName()
    {
        Assert.That(new SqlGenerator<OrderRecord>().ParameterNaming, Is.EqualTo(ParameterNaming.PropertyName));
    }

    [Test]
    public void GenerateInsertCommand_WithIntegerKey_OmitsKeyAndReturnsGeneratedValue()
    {
        var generator = new SqlGenerator<ImplicitKeyWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("declare @inserted table ([Id] sql_variant); insert into [ImplicitKey] ([Name]) output inserted.[Id] into @inserted values (@Name); select [Id] from @inserted;"));
    }

    [Test]
    public void GenerateInsertCommand_WithRequiredIntegerKey_InsertsKey()
    {
        var generator = new SqlGenerator<ProvidedKeyWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("insert into [ProvidedKey] ([Id], [Name]) values (@Id, @Name); select @@rowcount;"));
    }

    [Test]
    public void GenerateInsertCommand_WithIgnoreInsertKey_OmitsKeyAndReturnsGeneratedValue()
    {
        var generator = new SqlGenerator<GeneratedGuidWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("declare @inserted table ([Id] sql_variant); insert into [GeneratedGuid] ([Name]) output inserted.[Id] into @inserted values (@Name); select [Id] from @inserted;"));
    }

    [Test]
    public void GenerateInsertCommand_WithEntityAsRecord_UsesIdentifierAsGeneratedKey()
    {
        var generator = new SqlGenerator<WidgetEntity>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("declare @inserted table ([Identifier] sql_variant); insert into [Widgets] ([Name]) output inserted.[Identifier] into @inserted values (@Name); select [Identifier] from @inserted;"));
    }

    [Test]
    public void GenerateInsertCommand_WithPropertyNamedLikeKeyVariable_RenamesVariable()
    {
        var generator = new SqlGenerator<InsertedWriteRecord>();
        var sql = generator.GenerateInsertCommand().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("declare @_inserted table ([Id] sql_variant); insert into [Inserted] ([Inserted]) output inserted.[Id] into @_inserted values (@Inserted); select [Id] from @_inserted;"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithEntityAsRecord_FiltersByIdentifier()
    {
        var generator = new SqlGenerator<WidgetEntity>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Name], [Identifier] from [Widgets] where ([Identifier] = @Identifier);"));
    }

    [Test]
    public void GenerateGetByKeyQuery_WithEntityAsRecordAndIdProperty_DoesNotSelectIdentifier()
    {
        var generator = new SqlGenerator<GadgetEntity>();
        var sql = generator.GenerateGetByKeyQuery().Replace(Environment.NewLine, " ");

        Assert.That(sql, Is.EqualTo("select [Id], [Name] from [Gadgets] where ([Id] = @Id);"));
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

    [Table("Inserted")]
    public class InsertedWriteRecord
    {
        public Int32 Id { get; set; }

        public DateTimeOffset Inserted { get; set; }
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
}
