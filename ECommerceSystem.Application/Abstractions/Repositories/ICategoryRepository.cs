using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Application.Abstractions.Repositories;

public interface ICategoryRepository
{
    /// <summary>依設定的順序和名稱取得商品分類。</summary>
    /// <param name="activeOnly">是否只查詢啟用中的分類。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <param name="storeId">指定時只查詢該賣場有上架商品的分類。為 <see langword="null"/> 時查詢整個商城。</param>
    /// <returns>符合條件的分類清單。</returns>
    Task<IReadOnlyList<ListingCategory>> ListAsync(bool activeOnly, CancellationToken ct, Guid? storeId = null);
    /// <summary>檢查指定分類是否存在且已啟用。</summary>
    /// <param name="categoryId">要檢查的分類 ID。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>存在且啟用時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> IsActiveAsync(Guid categoryId, CancellationToken ct);
    /// <summary>新增或更新商品分類。</summary>
    /// <param name="category">要儲存的分類資料，包含名稱、排序、啟用狀態和圖示。</param>
    /// <param name="create">為 <see langword="true"/> 時新增分類，否則依分類 ID 更新。</param>
    /// <param name="ct">用來通知此非同步操作取消的權杖。</param>
    /// <returns>寫入一筆時為 <see langword="true"/>。違反唯一限制或查無更新目標時為 <see langword="false"/>。</returns>
    Task<bool> SaveAsync(ListingCategory category, bool create, CancellationToken ct);
}

