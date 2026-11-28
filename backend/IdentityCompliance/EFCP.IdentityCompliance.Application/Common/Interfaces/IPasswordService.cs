using EFCP.IdentityCompliance.Domain.Entities;

namespace EFCP.IdentityCompliance.Application.Common.Interfaces;

public interface IPasswordService
{
    string HashPassword(User user, string plainPassword);
    bool VerifyPassword(User user, string plainPassword, out bool needsRehash);
}
