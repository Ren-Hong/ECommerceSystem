using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Application.Abstractions.Repositories;

public sealed record ManagedListing(Guid ListingId, string Title, string? Description, decimal Price, int AvailableQuantity,
    byte Status, byte[] Version, Guid? CoverImageId, Guid? CategoryId, int ImageCount, string? PreviewImageKeys);

public sealed record MarketplaceListing(Guid ListingId, string StoreName, string Title, string? Description, decimal Price, int AvailableQuantity, Guid SellerId, Guid StoreId, Guid? CoverImageId, Guid? CategoryId, bool StoreHasAvatar);

public sealed record ListingForEdit(Listing Listing, byte[] Version);

public interface IListingRepository
{
    /// <summary>列出指定賣場尚未刪除的刊登資料，供商品管理使用。</summary>
    /// <param name="storeId">要查詢的賣場 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>含庫存、狀態、版本和照片摘要的刊登清單。</returns>
    Task<IReadOnlyList<ManagedListing>> ListOwnedAsync(Guid storeId, CancellationToken cancellationToken);

    /// <summary>查詢商城中已上架且仍有庫存的商品。</summary>
    /// <param name="storeId">指定時只查該賣場，為 <see langword="null"/> 時不限賣場。</param>
    /// <param name="categoryId">指定時只查該啟用分類，為 <see langword="null"/> 時不限分類。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>符合篩選條件的商品清單。</returns>
    Task<IReadOnlyList<MarketplaceListing>> ListPublishedAsync(Guid? storeId, Guid? categoryId, CancellationToken cancellationToken);

    /// <summary>依商品 ID 查詢仍在上架狀態的刊登詳情。</summary>
    /// <param name="listingId">要查詢的商品刊登 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>刊登詳情，包含目前可販售件數。查無上架商品時為 <see langword="null"/>。</returns>
    Task<MarketplaceListing?> FindPublishedAsync(Guid listingId, CancellationToken cancellationToken);

    /// <summary>查詢指定賣場尚未刪除的商品及其編輯版本。</summary>
    /// <param name="storeId">商品必須所屬的賣場 ID。</param>
    /// <param name="listingId">要查詢的商品刊登 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>商品和資料列版本。查無資料時為 <see langword="null"/>。</returns>
    Task<ListingForEdit?> FindOwnedAsync(Guid storeId, Guid listingId, CancellationToken cancellationToken);

    /// <summary>寫入新的商品刊登資料與初始庫存。</summary>
    /// <param name="listing">要新增的商品刊登資料。</param>
    /// <param name="utcNow">刊登建立時間，使用 UTC。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表新增商品的非同步工作。</returns>
    Task AddAsync(Listing listing, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>以資料列版本檢查併發變更，再更新商品刊登。</summary>
    /// <param name="listing">修改後的商品刊登資料，包含狀態及可販售庫存。</param>
    /// <param name="version">編輯前讀到的資料列版本。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>更新一筆商品時為 <see langword="true"/>，版本不符或查無資料時為 <see langword="false"/>。</returns>
    Task<bool> UpdateAsync(Listing listing, byte[] version, CancellationToken cancellationToken);
}





