using ECommerceSystem.Domain.Accounts;

namespace ECommerceSystem.Application.Abstractions.Repositories;

public interface IAccountRepository
{
    /// <summary>依帳號名稱查詢身分驗證所需的帳號資料。</summary>
    /// <param name="username">要查詢的登入帳號名稱。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>符合的帳號。查無資料時為 <see langword="null"/>。</returns>
    Task<Account?> FindByUsernameAsync(string username, CancellationToken cancellationToken);
    /// <summary>查詢帳號的會員身分等級和顯示名稱。</summary>
    /// <param name="accountId">要查詢的帳號 ID。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>帳號顯示資料。查無帳號時為 <see langword="null"/>。</returns>
    Task<AccountPresentation?> FindPresentationAsync(Guid accountId, CancellationToken cancellationToken);
    /// <summary>在帳號的密碼雜湊仍相符時更新最後登入時間。</summary>
    /// <param name="account">剛通過驗證的帳號，提供帳號 ID 和驗證時的密碼雜湊。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>更新一筆帳號時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    Task<bool> RecordSuccessfulLoginAsync(Account account, CancellationToken cancellationToken);
    /// <summary>新增會員帳號。</summary>
    /// <param name="username">新帳號的登入名稱。</param>
    /// <param name="displayName">介面上顯示的會員名稱。</param>
    /// <param name="passwordHash">已產生且可儲存的密碼雜湊。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>新增成功時為 <see langword="true"/>。帳號名稱重複時為 <see langword="false"/>。</returns>
    Task<bool> TryCreateAsync(string username, string displayName, string passwordHash, CancellationToken cancellationToken);
}

public sealed record AccountPresentation(string Level, string? DisplayName);
