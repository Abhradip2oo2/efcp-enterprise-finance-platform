using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class ApprovalAction : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid ApprovalStepId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public ApprovalDecision Decision { get; private set; }
    public string? Comment { get; private set; }
    public DateTime ActedAtUtc { get; private set; }

    public ApprovalStep? ApprovalStep { get; private set; }

    private ApprovalAction() { }

    public ApprovalAction(
        Guid tenantId,
        Guid approvalStepId,
        Guid actorUserId,
        ApprovalDecision decision,
        string? comment,
        DateTime actedAtUtc)
    {
        TenantId = tenantId;
        ApprovalStepId = approvalStepId;
        ActorUserId = actorUserId;
        Decision = decision;
        Comment = comment?.Trim();
        ActedAtUtc = actedAtUtc;
    }
}
