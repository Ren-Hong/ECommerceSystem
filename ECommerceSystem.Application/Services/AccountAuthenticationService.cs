using System.Text;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Application.Abstractions.Security;
using ECommerceSystem.Application.Abstractions.Services;
using ECommerceSystem.Application.Dtos;

namespace ECommerceSystem.Application.Services;

public sealed class AccountAuthenticationService(
    IAccountRepository accounts,
    IPasswordVerifier passwordVerifier) : IAccountAuthenticationService
{
    public async Task<AuthenticatedAccount?> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedUsername = username.Trim();
        if (normalizedUsername.Length is 0 or > 50 || password.Contains('\0') ||
            Encoding.UTF8.GetByteCount(password) > 72)
        {
            return null;
        }

        var account = await accounts.FindByUsernameAsync(normalizedUsername, cancellationToken);
        if (account is null || !passwordVerifier.Verify(password, account.PasswordHash))
        {
            return null;
        }

        if (!await accounts.RecordSuccessfulLoginAsync(account, cancellationToken))
        {
            return null;
        }

        return new AuthenticatedAccount(account.AccountId, account.Username, account.Level);
    }
}


