using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class LedgerRecord : IDomainEntity<Int64>, ICreationMoment
{
    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Id { get; set; }

    public Int64 Identifier { get; set; }
}
