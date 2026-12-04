namespace ECommerceSystem.Application.Abstractions.Security;

/// <summary>定義密碼驗證功能。</summary>
public interface IPasswordVerifier
{
    /// <summary>驗證明文密碼是否符合已儲存的密碼雜湊。</summary>
    /// <param name="password">使用者輸入的明文密碼。</param>
    /// <param name="passwordHash">帳號目前儲存的密碼雜湊。</param>
    /// <returns>密碼符合時為 <see langword="true"/>，否則為 <see langword="false"/>。</returns>
    bool Verify(string password, string passwordHash);
    /// <summary>為明文密碼產生可儲存的密碼雜湊。</summary>
    /// <param name="password">要雜湊的明文密碼。</param>
    /// <returns>供驗證時使用的雜湊字串。</returns>
    string Hash(string password);
}
