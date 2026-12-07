using ECommerceSystem.Application.Dtos;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Listings;
using ECommerceSystem.Domain.Orders;

namespace ECommerceSystem.Application.Services;

public sealed class CommerceService(ICommerceRepository repository, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public Task<CommerceOverview> OverviewAsync(CancellationToken ct) => repository.OverviewAsync(ct);

    public Task<IReadOnlyList<CartItem>> CartAsync(Guid actor, CancellationToken ct) => repository.CartAsync(actor, ct);

    public Task<bool> AddAsync(Guid actor, Guid listing, int? quantity, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync(token => repository.AddToCartAsync(actor, listing, quantity, token), ct);

    public Task RemoveAsync(Guid actor, Guid listing, CancellationToken ct) =>
        repository.RemoveFromCartAsync(actor, [listing], ct);

    public Task<Guid> CheckoutAsync(Guid actor, Guid orderId, IReadOnlyDictionary<Guid, byte[]> selections, IReadOnlyDictionary<Guid, int>? quantities, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var previous = await repository.LockOrderAsync(orderId, actor, token);
            if (previous?.BuyerId == actor)
                return previous.Id;

            var listingIds = selections.Keys.ToArray();
            var cart = await repository.CartAsync(actor, token, lockItems: true);
            var selected = cart.Where(item => listingIds.Contains(item.ListingId)).OrderBy(item => item.ListingId).ToArray();
            if (selected.Length != listingIds.Length || selected.Length == 0)
                throw new OrderRuleException("有商品已從購物車移除，請重新整理。");
            if (selected.Any(item => item.SellerId != selected[0].SellerId))
                throw new OrderRuleException("每次只能結帳同一位賣家的商品。");

            if (selected.Any(item => !item.Version.AsSpan().SequenceEqual(selections[item.ListingId])))
                throw new OrderRuleException("商品狀態或價格已變更，請重新整理購物車。");

            if (selected.Any(item => quantities is not null &&
                (!quantities.TryGetValue(item.ListingId, out var quantity) || item.Quantity != quantity)))
                throw new OrderRuleException("購物車件數已變更，請重新確認。");

            var items = selected.Select(item => new PurchasedItem(item.ListingId, item.Title, new Money(item.Price), item.Quantity)).ToArray();
            var order = Order.Place(orderId, actor, selected[0].SellerId, items);
            foreach (var item in selected)
            {
                if (!await repository.ReserveAsync(item.ListingId, item.Version, item.Quantity, token))
                    throw new OrderRuleException("商品庫存不足、已下架或改價，請重新確認購物車。");
            }

            await repository.InsertOrderAsync(order, items, clock.GetUtcNow().UtcDateTime, token);
            await repository.RemoveFromCartAsync(actor, listingIds, token);
            return order.Id;
        }, ct);

    public Task<IReadOnlyList<OrderSummary>> OrdersAsync(Guid actor, bool buying, CancellationToken ct) =>
        repository.ListOrdersAsync(actor, buying, ct);

    public Task<OrderDetails?> DetailsAsync(Guid actor, Guid id, CancellationToken ct) =>
        repository.DetailsAsync(actor, id, ct);

    public Task<PartnerOrder?> PartnerOrderAsync(Guid id, CancellationToken ct) =>
        repository.PartnerOrderAsync(id, ct);

    public Task<bool> AdvanceAsync(Guid actor, Guid id, OrderAction action, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var order = await repository.LockOrderAsync(id, actor, token);
            if (order is null) return false;
            order.Advance(actor, action);
            await repository.UpdateOrderAsync(order, clock.GetUtcNow().UtcDateTime, token);
            return true;
        }, ct);
}




