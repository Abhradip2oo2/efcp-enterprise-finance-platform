using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class ApprovalRule : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid WorkflowId { get; private set; }
    public int StepOrder { get; private set; }
    public decimal MinAmount { get; private set; }
    public decimal? MaxAmount { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public string RequiredRoleName { get; private set; } = string.Empty;
    public int SlaHours { get; private set; } = 48;
    public bool IsParallelGroup { get; private set; }

    public ApprovalWorkflow? Workflow { get; private set; }

    private ApprovalRule() { }

    public ApprovalRule(
        Guid tenantId,
        Guid workflowId,
        int stepOrder,
        decimal minAmount,
        decimal? maxAmount,
        Guid? departmentId,
        string requiredRoleName,
        int slaHours = 48,
        bool isParallelGroup = false)
    {
        if (stepOrder <= 0)
            throw new DomainException("rule.invalid_order", "StepOrder must be greater than zero.");
        if (minAmount < 0m)
            throw new DomainException("rule.invalid_min_amount", "MinAmount cannot be negative.");
        if (maxAmount.HasValue && maxAmount.Value < minAmount)
            throw new DomainException("rule.invalid_range", "MaxAmount cannot be less than MinAmount.");
        if (string.IsNullOrWhiteSpace(requiredRoleName))
            throw new DomainException("rule.invalid_role", "RequiredRoleName is required.");

        TenantId = tenantId;
        WorkflowId = workflowId;
        StepOrder = stepOrder;
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        DepartmentId = departmentId;
        RequiredRoleName = requiredRoleName.Trim();
        SlaHours = Math.Max(1, slaHours);
        IsParallelGroup = isParallelGroup;
    }

    public bool Matches(decimal invoiceTotal, Guid? invoiceDepartmentId)
    {
        var amountMatches = invoiceTotal >= MinAmount && (!MaxAmount.HasValue || invoiceTotal <= MaxAmount.Value);
        var deptMatches = !DepartmentId.HasValue || DepartmentId == invoiceDepartmentId;
        return amountMatches && deptMatches;
    }
}
