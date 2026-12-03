using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Models;

public record Order : DomainEntityBase<OrderKey>, ICreationMoment, IRevisionMoment
{
    public IReadOnlyList<Guid> AccessRoleIds { get; set; } = [];

    public DateTimeOffset CreationMoment { get; set; }

    public TimeOnly? CutoffAt { get; set; }

    public DateOnly DueOn { get; set; }

    public String Name { get; set; } = String.Empty;

    public DateTimeOffset RevisionMoment { get; set; }

    public DateOnly? ShippedOn { get; set; }
}
