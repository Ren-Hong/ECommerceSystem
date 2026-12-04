using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Domain.Orders;

public enum OrderStatus : byte { PendingPayment = 1, AwaitingShipment, Shipped, Completed, Cancelled }
public enum OrderAction { Pay, Ship, Complete, Cancel }

public sealed record PurchasedItem(Guid ListingId, string Title, Money Price, int Quantity = 1);

public sealed class Order
{
    public Guid Id { get; }
    public Guid BuyerId { get; }
    public Guid SellerId { get; }
    public OrderStatus Status { get; private set; }

    private Order(Guid id, Guid buyerId, Guid sellerId, OrderStatus status)
    {
        Id = id;
        BuyerId = buyerId;
        SellerId = sellerId;
        Status = status;
    }

    public static Order Place(Guid id, Guid buyerId, Guid sellerId, IReadOnlyList<PurchasedItem> items)
    {
        if (items.Any(item => item.Quantity is <= 0 or > Listing.MaxQuantity))
            throw new OrderRuleException("商品數量無效。");
        if (buyerId == sellerId || items.Count == 0 || items.Select(item => item.ListingId).Distinct().Count() != items.Count)
            throw new OrderRuleException("訂單須包含不同商品，且不能購買自己的商品。");

        return new Order(id, buyerId, sellerId, OrderStatus.PendingPayment);
    }

    public static Order Restore(Guid id, Guid buyerId, Guid sellerId, OrderStatus status) =>
        new(id, buyerId, sellerId, status);

    public static Money TotalFor(IEnumerable<PurchasedItem> items) => new(items.Sum(item => item.Price.Amount * item.Quantity));

    public void Advance(Guid actorId, OrderAction action)
    {
        Status = (Status, action) switch
        {
            (OrderStatus.PendingPayment, OrderAction.Pay) when actorId == BuyerId => OrderStatus.AwaitingShipment,
            (OrderStatus.PendingPayment, OrderAction.Cancel) when actorId == BuyerId || actorId == SellerId => OrderStatus.Cancelled,
            (OrderStatus.AwaitingShipment, OrderAction.Ship) when actorId == SellerId => OrderStatus.Shipped,
            (OrderStatus.Shipped, OrderAction.Complete) when actorId == BuyerId => OrderStatus.Completed,
            _ => throw new OrderRuleException("目前狀態或身分無法執行此操作。")
        };
    }
}

public sealed class OrderRuleException(string message) : Exception(message);

