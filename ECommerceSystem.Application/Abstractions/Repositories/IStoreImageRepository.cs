namespace ECommerceSystem.Application.Abstractions.Repositories;

public enum StoreImageSlot { Avatar, Cover }

public sealed record StoreImage(string MediaType, byte[] Content);
public sealed record StoreImageAvailability(bool HasAvatar, bool HasCover);

public interface IStoreImageRepository
{
    /// <summary>查詢賣場是否已設定頭像與封面。</summary>
    /// <param name="storeId">要查詢的賣場 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>頭像與封面的存在狀態。查無賣場時為 <see langword="null"/>。</returns>
    Task<StoreImageAvailability?> FindAvailabilityAsync(Guid storeId, CancellationToken ct);
    /// <summary>讀取賣場頭像或封面的媒體類型與資料。</summary>
    /// <param name="storeId">圖片所屬的賣場 ID。</param>
    /// <param name="slot">要讀取頭像或封面。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>圖片內容。賣場或圖片不存在時為 <see langword="null"/>。</returns>
    Task<StoreImage?> ReadAsync(Guid storeId, StoreImageSlot slot, CancellationToken ct);
    /// <summary>由賣場擁有者新增、替換或移除賣場圖片。</summary>
    /// <param name="storeId">要更新圖片的賣場 ID。</param>
    /// <param name="ownerId">執行操作的賣場擁有者帳號 ID。</param>
    /// <param name="slot">要儲存或移除頭像或封面。</param>
    /// <param name="image">新圖片的媒體類型及位元組。為 <see langword="null"/> 時移除圖片。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>更新一筆賣場資料時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> SaveAsync(Guid storeId, Guid ownerId, StoreImageSlot slot, StoreImage? image, CancellationToken ct);
}
