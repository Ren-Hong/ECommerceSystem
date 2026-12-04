using ECommerceSystem.Domain.Stores;

namespace ECommerceSystem.Application.Abstractions.Repositories;

public interface IStoreRepository
{
    /// <summary>依賣場 ID 查詢賣場資料。</summary>
    /// <param name="storeId">要查詢的賣場 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>符合的賣場。查無資料時為 <see langword="null"/>。</returns>
    Task<Store?> FindByIdAsync(Guid storeId, CancellationToken cancellationToken);

    /// <summary>查詢指定帳號所擁有的賣場。</summary>
    /// <param name="ownerAccountId">賣場擁有者的帳號 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>帳號擁有的賣場。尚未建立時為 <see langword="null"/>。</returns>
    Task<Store?> FindByOwnerAsync(Guid ownerAccountId, CancellationToken cancellationToken);
    /// <summary>為指定擁有者新增賣場。</summary>
    /// <param name="store">新賣場資料，包含擁有者帳號 ID、名稱和介紹。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>新增成功時為 <see langword="true"/>。該擁有者已有賣場時為 <see langword="false"/>。</returns>
    Task<bool> TryAddAsync(Store store, CancellationToken cancellationToken);
    /// <summary>依賣場和擁有者 ID 更新賣場名稱、介紹與更新時間。</summary>
    /// <param name="store">修改後的賣場資料。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>更新一筆賣場時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> UpdateAsync(Store store, CancellationToken cancellationToken);
}

