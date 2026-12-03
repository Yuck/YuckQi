using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class Tag : IDomainEntity<TagKey>, ICreationMoment
{
    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public TagKey Identifier { get; set; }

    public String Name { get; set; } = String.Empty;
}
