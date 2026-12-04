using ECommerceSystem.Application.Abstractions.Security;

namespace ECommerceSystem.Infrastructure.Security;

public sealed class BCryptPasswordVerifier : IPasswordVerifier
{
    public bool Verify(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);
}
