using EFCP.FinanceInvoice.Application.Common.Interfaces;

namespace EFCP.FinanceInvoice.Infrastructure.MultiTenancy;

public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;

    public void SetTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        TenantId = tenantId;
    }

    public void Clear() => TenantId = null;
}
