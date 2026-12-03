namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class CustomerRecord
{
    public CustomerAddress? Address { get; set; }

    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Id { get; set; }

    public String Name { get; set; } = String.Empty;

    public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Version { get; set; }
}
