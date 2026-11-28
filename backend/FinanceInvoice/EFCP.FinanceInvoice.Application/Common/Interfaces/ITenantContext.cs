namespace EFCP.FinanceInvoice.Application.Common.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
    bool HasTenant { get; }
    void SetTenant(Guid tenantId);
    void Clear();
}
