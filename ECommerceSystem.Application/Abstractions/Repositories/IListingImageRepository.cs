using ECommerceSystem.Application.Dtos;
namespace ECommerceSystem.Application.Abstractions.Repositories;

public interface IListingImageRepository
{
    /// <summary>依顯示順序查詢商品照片 ID。</summary>
    /// <param name="listingId">要查看照片的商品刊登 ID。</param>
    /// <param name="actorId">目前查看商品的帳號 ID，用來判斷是否為賣場擁有者。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>照片 ID 清單。可查看但沒有照片時為空清單，商品不存在或無權查看時為 <see langword="null"/>。</returns>
    Task<IReadOnlyList<Guid>?> ListAsync(Guid listingId, Guid actorId, CancellationToken ct);
    /// <summary>讀取可查看的商品照片及其媒體類型。</summary>
    /// <param name="imageId">要讀取的照片 ID。</param>
    /// <param name="actorId">目前查看照片的帳號 ID，用來判斷是否為賣場擁有者。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>照片內容。查無照片或無權查看時為 <see langword="null"/>。</returns>
    Task<ListingImageContent?> ReadAsync(Guid imageId, Guid actorId, CancellationToken ct);
    /// <summary>鎖定可管理照片的商品，取得新增照片可用的下一個排序位置。</summary>
    /// <param name="listingId">要新增或調整照片的商品刊登 ID。</param>
    /// <param name="actorId">執行照片管理的帳號 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>下一個排序值。商品不存在、狀態不符或操作者不是擁有者時為 <see langword="null"/>。</returns>
    Task<int?> LockNextPositionAsync(Guid listingId, Guid actorId, CancellationToken ct);
    /// <summary>在指定排序位置儲存商品照片。</summary>
    /// <param name="listingId">照片所屬的商品刊登 ID。</param>
    /// <param name="position">新照片的排序值。</param>
    /// <param name="image">要儲存的圖片位元組和媒體類型。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表寫入照片的非同步工作。</returns>
    Task AddAsync(Guid listingId, int position, ListingImageUpload image, CancellationToken ct);
    /// <summary>刪除操作者有權管理的商品照片。</summary>
    /// <param name="listingId">照片所屬的商品刊登 ID。</param>
    /// <param name="imageId">要刪除的照片 ID。</param>
    /// <param name="actorId">執行刪除的帳號 ID，須為賣場擁有者。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>刪除一張照片時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> RemoveAsync(Guid listingId, Guid imageId, Guid actorId, CancellationToken ct);
    /// <summary>在商品刪除交易中移除該商品的所有照片。</summary>
    Task RemoveAllForListingAsync(Guid listingId, CancellationToken ct);
    /// <summary>依傳入順序更新商品照片排序，並沿用原有的排序位置。</summary>
    /// <param name="listingId">要重新排序的商品刊登 ID。</param>
    /// <param name="imageIds">所有要排序的照片 ID，依期望的顯示順序排列。</param>
    /// <param name="temporaryStart">高於既有排序值的暫存起點，避免重新分配排序時撞到唯一限制。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表更新排序的非同步工作。</returns>
    Task SetOrderAsync(Guid listingId, IReadOnlyList<Guid> imageIds, int temporaryStart, CancellationToken ct);
}


