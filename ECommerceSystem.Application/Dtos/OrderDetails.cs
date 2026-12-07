namespace ECommerceSystem.Application.Dtos;

public sealed record OrderDetails(OrderSummary Summary, bool IsBuyer, IReadOnlyList<OrderLine> Items);
