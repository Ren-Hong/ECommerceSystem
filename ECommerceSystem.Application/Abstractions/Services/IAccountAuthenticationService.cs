using ECommerceSystem.Application.Dtos;

namespace ECommerceSystem.Application.Abstractions.Services;

/// <summary>處理登入帳號的身分驗證。</summary>
public interface IAccountAuthenticationService
{
    /// <summary>驗證帳號密碼並記錄成功登入的時間。</summary>
    /// <param name="username">登入使用的帳號名稱。</param>
    /// <param name="password">使用者輸入的明文密碼。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>驗證後的帳號資料。驗證失敗時為 <see langword="null"/>。</returns>
    Task<AuthenticatedAccount?> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken);
}

