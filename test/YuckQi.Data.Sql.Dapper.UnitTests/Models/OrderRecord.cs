using YuckQi.Data.Sql.Dapper.Schema.Attributes;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Models;

[Table("orders", Schema = "sales")]
public record OrderRecord
{
    [Key]
    public Guid Id { get; set; }

    public String Name { get; set; } = String.Empty;

    public DateOnly DueOn { get; set; }

    public DateOnly? ShippedOn { get; set; }

    public TimeOnly? CutoffAt { get; set; }

    public IReadOnlyList<Guid> AccessRoleIds { get; set; } = [];

    [Column("created_at")]
    [IgnoreUpdate]
    public DateTimeOffset CreationMoment { get; set; }

    public DateTimeOffset RevisionMoment { get; set; }

    [IgnoreInsert]
    public DateTimeOffset? ArchivedAt { get; set; }

    [ReadOnly(true)]
    public String? Summary { get; set; }

    [IgnoreSelect]
    public String? SearchText { get; set; }

    [NotMapped]
    public String? Scratch { get; set; }
}
