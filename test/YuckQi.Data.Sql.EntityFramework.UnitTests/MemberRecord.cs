namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class MemberRecord
{
    public Int32 Id { get; set; }

    public String Name { get; set; } = String.Empty;

    public TeamRecord? Team { get; set; }

    public Int32 TeamId { get; set; }
}
