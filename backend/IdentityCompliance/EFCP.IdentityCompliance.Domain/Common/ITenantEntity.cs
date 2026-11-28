namespace EFCP.IdentityCompliance.Domain.Common;

/// <summary>
/// Marker interface for all tenant-owned records isolated by TenantId.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; }
}
