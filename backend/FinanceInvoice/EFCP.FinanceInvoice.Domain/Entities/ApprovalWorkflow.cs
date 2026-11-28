using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class ApprovalWorkflow : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;

    public ICollection<ApprovalRule> Rules { get; private set; } = new List<ApprovalRule>();

    private ApprovalWorkflow() { }

    public ApprovalWorkflow(Guid tenantId, string name, bool isDefault = true)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("workflow.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("workflow.invalid_name", "Workflow name is required.");

        TenantId = tenantId;
        Name = name.Trim();
        IsDefault = isDefault;
        IsActive = true;
    }

    public void Update(string name, bool isDefault, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("workflow.invalid_name", "Workflow name is required.");
        Name = name.Trim();
        IsDefault = isDefault;
        IsActive = isActive;
    }
}
