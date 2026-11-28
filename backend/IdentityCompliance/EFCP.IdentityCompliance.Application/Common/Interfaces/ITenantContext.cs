namespace EFCP.IdentityCompliance.Application.Common.Interfaces;

/// <summary>
/// Scoped tenant context resolved from validated authentication claims (or explicit pre-auth slug lookup).
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    bool HasTenant { get; }
    void SetTenant(Guid tenantId);
    void Clear();
}
