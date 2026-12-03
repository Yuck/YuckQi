using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class Customer : IDomainEntity<Int32>, ICreationMoment, IRevisionMoment
{
    public String City { get; set; } = String.Empty;

    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Identifier { get; set; }

    public String Name { get; set; } = String.Empty;

    public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Version { get; set; }
}
