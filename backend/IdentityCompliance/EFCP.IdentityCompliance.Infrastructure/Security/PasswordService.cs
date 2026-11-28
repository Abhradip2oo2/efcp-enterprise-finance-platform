using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace EFCP.IdentityCompliance.Infrastructure.Security;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string plainPassword) =>
        _hasher.HashPassword(user, plainPassword);

    public bool VerifyPassword(User user, string plainPassword, out bool needsRehash)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, plainPassword);
        needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
