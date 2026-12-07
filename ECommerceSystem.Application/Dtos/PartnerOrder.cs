namespace ECommerceSystem.Application.Dtos;

public sealed record PartnerOrder(Guid OrderId, string OrderNo, decimal Total, byte Status,
    DateTime CreatedAt, IReadOnlyList<OrderLine> Items);
