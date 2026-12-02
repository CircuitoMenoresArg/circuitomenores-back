using Application.Interfaces.Security;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Security;

/// <summary>
/// Implementación de hashing seguro usando PBKDF2 con salt mediante ASP.NET Core Identity PasswordHasher.
/// </summary>
public sealed class PasswordHasherService : IPasswordHasherService
{
    private static readonly object DummyUser = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);
        return _hasher.HashPassword(DummyUser, secret);
    }

    public bool Verify(string hash, string secret)
    {
        if (string.IsNullOrWhiteSpace(hash) || string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        var result = _hasher.VerifyHashedPassword(DummyUser, hash, secret);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
