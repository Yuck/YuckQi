using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class CounterRecord : IDomainEntity<Int32>, ICreationMoment
{
    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int64 Id { get; set; }

    public Int32 Identifier { get; set; }
}
