using System.Text;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Application.Abstractions.Security;

namespace ECommerceSystem.Application.Services;

public enum RegistrationResult { Created, InvalidInput, UsernameTaken }

public sealed class AccountRegistrationService(IAccountRepository accounts, IPasswordVerifier passwords)
{
    public async Task<RegistrationResult> RegisterAsync(
        string username, string displayName, string password, CancellationToken cancellationToken)
    {
        username = username.Trim();
        displayName = displayName.Trim();
        if (username.Length is 0 or > 50 || displayName.Length is 0 or > 100 ||
            password.Length < 8 || Encoding.UTF8.GetByteCount(password) > 72 ||
            string.IsNullOrWhiteSpace(password) || password.Contains('\0'))
        {
            return RegistrationResult.InvalidInput;
        }

        return await accounts.TryCreateAsync(username, displayName, passwords.Hash(password), cancellationToken)
            ? RegistrationResult.Created
            : RegistrationResult.UsernameTaken;
    }
}
