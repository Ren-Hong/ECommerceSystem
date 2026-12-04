using ECommerceSystem.Domain.Orders;

namespace ECommerceSystem.Application.Abstractions.Repositories;

public sealed record CartItem(Guid ListingId, Guid SellerId, string StoreName, string Title, decimal Price, byte Status,
    byte[] Version, int Quantity, int AvailableQuantity, Guid? CoverImageId, Guid StoreId, bool StoreHasAvatar);
public sealed record OrderSummary(Guid OrderId, string OrderNo, string Counterparty, decimal Total, byte Status,
    DateTime CreatedAt, DateTime? PaidAt, DateTime? ShippedAt, DateTime? CompletedAt, DateTime? CancelledAt);
public sealed record OrderLine(Guid ListingId, string Title, decimal Price, int Quantity);
public sealed record OrderDetails(OrderSummary Summary, bool IsBuyer, IReadOnlyList<OrderLine> Items);

public sealed record CommerceOverview(long Accounts, long Stores, long Listed, long PendingPayment,
    long AwaitingShipment, long Completed);

public interface ICommerceRepository
{
    /// <summary>取得後台使用的帳號、賣場、可購買商品及各訂單狀態統計。</summary>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>各項統計的筆數。</returns>
    Task<CommerceOverview> OverviewAsync(CancellationToken ct);

    /// <summary>取得買家的購物車項目及商品目前的價格、庫存和資料列版本。</summary>
    /// <param name="buyer">要查詢的買家帳號 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <param name="lockItems">是否在目前交易中鎖定購物車項目。結帳時使用，以防件數在建立訂單前被更改。</param>
    /// <returns>買家的購物車項目清單。</returns>
    Task<IReadOnlyList<CartItem>> CartAsync(Guid buyer, CancellationToken ct, bool lockItems = false);

    /// <summary>將可買的商品加入購物車，或設定既有項目的件數。</summary>
    /// <param name="buyer">要操作購物車的買家帳號 ID。</param>
    /// <param name="listingId">要加入購物車或更新件數的商品刊登 ID。</param>
    /// <param name="quantity">要設定的件數。為 <see langword="null"/> 時，新項目預設為一件，既有項目保留原件數。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>商品狀態、庫存和賣家身分符合購買條件時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> AddToCartAsync(Guid buyer, Guid listingId, int? quantity, CancellationToken ct);

    /// <summary>從指定買家的購物車移除商品。</summary>
    /// <param name="buyer">要操作購物車的買家帳號 ID。</param>
    /// <param name="listingIds">要移除的商品刊登 ID 清單。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表移除操作的非同步工作。</returns>
    Task RemoveFromCartAsync(Guid buyer, Guid[] listingIds, CancellationToken ct);

    /// <summary>在商品仍上架、版本相符且庫存足夠時，扣減本次下單的可販售庫存。</summary>
    /// <param name="listingId">要保留庫存的商品刊登 ID。</param>
    /// <param name="version">買家確認時的資料列版本，用來檢查商品是否已變更。</param>
    /// <param name="quantity">此筆訂單要保留的件數。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>成功保留件數時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> ReserveAsync(Guid listingId, byte[] version, int quantity, CancellationToken ct);

    /// <summary>寫入訂單主檔與各商品在下單時的名稱、單價和件數。</summary>
    /// <param name="order">要建立的訂單，包含訂單 ID、買家、賣家與初始狀態。</param>
    /// <param name="items">下單時的商品資料，用來寫入明細並計算總額。</param>
    /// <param name="now">訂單建立時間，使用 UTC。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表寫入訂單及明細的非同步工作。</returns>
    Task InsertOrderAsync(Order order, IReadOnlyList<PurchasedItem> items, DateTime now, CancellationToken ct);

    /// <summary>在目前交易中鎖定訂單，並確認操作者是該訂單的買家或賣家。</summary>
    /// <param name="orderId">要鎖定的訂單 ID。</param>
    /// <param name="actor">目前執行操作的帳號 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>鎖定後的訂單。查無訂單或操作者無權存取時為 <see langword="null"/>。</returns>
    Task<Order?> LockOrderAsync(Guid orderId, Guid actor, CancellationToken ct);

    /// <summary>儲存訂單的新狀態和對應時間。取消待付款訂單時，釋放尚未補回的庫存。</summary>
    /// <param name="order">已套用領域狀態轉換的訂單。</param>
    /// <param name="now">本次狀態變更時間，使用 UTC。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表訂單更新的非同步工作。</returns>
    Task UpdateOrderAsync(Order order, DateTime now, CancellationToken ct);

    /// <summary>查詢帳號的購買或銷售訂單，並回傳各筆訂單的交易對方。</summary>
    /// <param name="actor">目前登入並查詢訂單的帳號 ID。</param>
    /// <param name="buying">為 <see langword="true"/> 時查我的購買，否則查我的銷售。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>依建立時間由新到舊排列的訂單摘要。</returns>
    Task<IReadOnlyList<OrderSummary>> ListOrdersAsync(Guid actor, bool buying, CancellationToken ct);

    /// <summary>查詢一筆訂單的摘要、明細和目前操作者的買家身分。</summary>
    /// <param name="actor">目前登入並查看訂單的帳號 ID。</param>
    /// <param name="id">要查詢的訂單 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>訂單詳情。訂單不存在或操作者不是交易當事人時為 <see langword="null"/>。</returns>
    Task<OrderDetails?> DetailsAsync(Guid actor, Guid id, CancellationToken ct);
}



