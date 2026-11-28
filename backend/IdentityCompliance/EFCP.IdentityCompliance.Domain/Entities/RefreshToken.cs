using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class RefreshToken : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public string? CreatedByIp { get; private set; }

    public User? User { get; private set; }

    private RefreshToken() { }

    public RefreshToken(Guid tenantId, Guid userId, string tokenHash, DateTime expiresAtUtc, string? createdByIp = null)
    {
        if (tenantId == Guid.Empty || userId == Guid.Empty)
            throw new DomainException("refresh_token.invalid_owner", "TenantId and UserId are required.");
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("refresh_token.invalid_hash", "TokenHash is required.");

        TenantId = tenantId;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedByIp = createdByIp;
    }

    public bool IsActive(DateTime utcNow) => RevokedAtUtc is null && ExpiresAtUtc > utcNow;

    public void Revoke(DateTime utcNow, string? replacedByTokenHash = null)
    {
        if (RevokedAtUtc is not null)
            return;
        RevokedAtUtc = utcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
