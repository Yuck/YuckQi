using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class TeamRecord : IDomainEntity<Int32>
{
    public Int32 Id { get; set; }

    public Int32 Identifier { get => Id; set => Id = value; }

    public List<MemberRecord> Members { get; set; } = [];

    public String Name { get; set; } = String.Empty;
}
