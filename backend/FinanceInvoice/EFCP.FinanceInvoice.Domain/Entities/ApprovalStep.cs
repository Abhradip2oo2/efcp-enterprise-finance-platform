using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class ApprovalStep : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public int StepOrder { get; private set; }
    public string RequiredRoleName { get; private set; } = string.Empty;
    public Guid? AssignedUserId { get; private set; }
    public Guid? DelegatedToUserId { get; private set; }
    public bool IsParallelGroup { get; private set; }
    public ApprovalStepStatus Status { get; private set; } = ApprovalStepStatus.Pending;
    public DateTime? DueAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Invoice? Invoice { get; private set; }
    public ICollection<ApprovalAction> Actions { get; private set; } = new List<ApprovalAction>();

    private ApprovalStep() { }

    public ApprovalStep(
        Guid tenantId,
        Guid invoiceId,
        int stepOrder,
        string requiredRoleName,
        Guid? assignedUserId,
        bool isParallelGroup,
        DateTime? dueAtUtc)
    {
        TenantId = tenantId;
        InvoiceId = invoiceId;
        StepOrder = stepOrder;
        RequiredRoleName = requiredRoleName;
        AssignedUserId = assignedUserId;
        IsParallelGroup = isParallelGroup;
        DueAtUtc = dueAtUtc;
        Status = ApprovalStepStatus.Pending;
    }

    public void Activate()
    {
        if (Status != ApprovalStepStatus.Pending)
            throw new DomainException("step.invalid_activation", $"Cannot activate step in '{Status}' status.");
        Status = ApprovalStepStatus.Active;
    }

    public void DelegateTo(Guid delegateUserId)
    {
        if (Status != ApprovalStepStatus.Active)
            throw new DomainException("step.cannot_delegate", "Only active steps can be delegated.");
        DelegatedToUserId = delegateUserId;
    }

    public void Complete(ApprovalDecision decision)
    {
        if (Status != ApprovalStepStatus.Active)
            throw new DomainException("step.not_active", $"Cannot act on step in '{Status}' status.");

        Status = decision switch
        {
            ApprovalDecision.Approve => ApprovalStepStatus.Approved,
            ApprovalDecision.Reject => ApprovalStepStatus.Rejected,
            ApprovalDecision.RequestChanges => ApprovalStepStatus.ChangesRequested,
            _ => throw new ArgumentOutOfRangeException(nameof(decision))
        };
    }

    public void Cancel()
    {
        if (Status is ApprovalStepStatus.Pending or ApprovalStepStatus.Active)
            Status = ApprovalStepStatus.Cancelled;
    }
}
