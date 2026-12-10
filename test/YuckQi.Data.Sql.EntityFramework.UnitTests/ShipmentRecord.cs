using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class ShipmentRecord : IDomainEntity<Int32>
{
    public DateOnly DispatchDay { get; set; }

    public DateTimeOffset DispatchMoment { get; set; }

    public DateTime DueMoment { get; set; }

    public Int32 Id { get; set; }

    public Int32 Identifier { get => Id; set => Id = value; }

    public Boolean IsFragile { get; set; }

    public ShipmentState? PreviousState { get; set; }

    public Int32? Priority { get; set; }

    public ShipmentState ReportedState { get; set; }

    public ShipmentState State { get; set; }

    public Guid TrackingCode { get; set; }

    public String Url { get; set; } = String.Empty;

    public String URL { get; set; } = String.Empty;
}
