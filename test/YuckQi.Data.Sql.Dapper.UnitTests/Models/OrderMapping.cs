using Moq;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.Dapper.UnitTests.Models;

public static class OrderMapping
{
    public static readonly Guid FirstRoleId = Guid.Parse("8f0c2d4e-1b3a-4c5d-9e6f-708192a3b4c5");
    public static readonly Guid SecondRoleId = Guid.Parse("1a2b3c4d-5e6f-4a8b-9c0d-e1f203142536");
    public static readonly Guid OrderId = Guid.Parse("3e1d5c7b-9a8f-4e6d-b5c4-a3b2c1d0e9f8");

    public static IMapper CreateMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<OrderRecord>(It.IsAny<Object>())).Returns<Object>(t => ToRecord((Order) t));
        mapper.Setup(t => t.Map<Order>(It.IsAny<Object>())).Returns<Object>(t => ToEntity((OrderRecord) t));
        mapper.Setup(t => t.Map<IReadOnlyCollection<Order>>(It.IsAny<Object>())).Returns<Object>(t => ((IEnumerable<OrderRecord>) t).Select(ToEntity).ToArray());

        return mapper.Object;
    }

    public static IMapper CreateNullMapper()
    {
        var mapper = new Mock<IMapper>();

        mapper.Setup(t => t.Map<OrderRecord?>(It.IsAny<Object>())).Returns((OrderRecord?) null);

        return mapper.Object;
    }

    public static Order CreateOrder()
    {
        return new Order
        {
            Identifier = new OrderKey(OrderId),
            Name = "Spring catalogue",
            DueOn = new DateOnly(2026, 3, 14),
            ShippedOn = new DateOnly(2026, 3, 12),
            CutoffAt = new TimeOnly(16, 45),
            AccessRoleIds = [FirstRoleId, SecondRoleId],
            CreationMoment = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
            RevisionMoment = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)
        };
    }

    public static OrderRecord ToRecord(Order order)
    {
        return new OrderRecord
        {
            Id = order.Identifier.Value,
            Name = order.Name,
            DueOn = order.DueOn,
            ShippedOn = order.ShippedOn,
            CutoffAt = order.CutoffAt,
            AccessRoleIds = order.AccessRoleIds,
            CreationMoment = order.CreationMoment,
            RevisionMoment = order.RevisionMoment,
            SearchText = order.Name.ToLowerInvariant()
        };
    }

    public static Order ToEntity(OrderRecord record)
    {
        return new Order
        {
            Identifier = new OrderKey(record.Id),
            Name = record.Name,
            DueOn = record.DueOn,
            ShippedOn = record.ShippedOn,
            CutoffAt = record.CutoffAt,
            AccessRoleIds = record.AccessRoleIds,
            CreationMoment = record.CreationMoment,
            RevisionMoment = record.RevisionMoment
        };
    }
}
