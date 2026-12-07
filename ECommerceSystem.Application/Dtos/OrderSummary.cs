namespace ECommerceSystem.Application.Dtos;

public sealed record OrderSummary(Guid OrderId, string OrderNo, string Counterparty, decimal Total, byte Status,
    DateTime CreatedAt, DateTime? PaidAt, DateTime? ShippedAt, DateTime? CompletedAt, DateTime? CancelledAt);
