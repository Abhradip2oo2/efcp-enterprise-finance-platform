namespace EFCP.FinanceInvoice.Domain.Common;

public interface ITenantEntity
{
    Guid TenantId { get; }
}
