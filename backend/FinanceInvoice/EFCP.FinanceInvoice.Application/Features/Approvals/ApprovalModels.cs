using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Entities;

namespace EFCP.FinanceInvoice.Application.Features.Approvals;

public sealed record ApprovalRuleInput(
    int StepOrder,
    decimal MinAmount,
    decimal? MaxAmount,
    Guid? DepartmentId,
    string RequiredRoleName,
    int SlaHours = 48,
    bool IsParallelGroup = false);

public sealed record SaveApprovalWorkflowRequest(
    string Name,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<ApprovalRuleInput> Rules);

public sealed record ApprovalRuleDto(
    Guid Id,
    int StepOrder,
    decimal MinAmount,
    decimal? MaxAmount,
    Guid? DepartmentId,
    string RequiredRoleName,
    int SlaHours,
    bool IsParallelGroup);

public sealed record ApprovalWorkflowDto(
    Guid Id,
    string Name,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<ApprovalRuleDto> Rules);

public sealed record ApprovalStepDto(
    Guid StepId,
    Guid InvoiceId,
    string InvoiceNumber,
    string VendorName,
    decimal GrandTotal,
    string Currency,
    int StepOrder,
    string RequiredRoleName,
    Guid? AssignedUserId,
    Guid? DelegatedToUserId,
    bool IsParallelGroup,
    string Status,
    DateTime? DueAtUtc);

public sealed record ApprovalActionRequest(string? Comment);

public sealed record DelegateApprovalRequest(Guid DelegateToUserId, string? Comment);

public sealed record ApprovalHistoryItemDto(
    Guid ActionId,
    Guid ApprovalStepId,
    Guid InvoiceId,
    string InvoiceNumber,
    int StepOrder,
    Guid ActorUserId,
    string Decision,
    string? Comment,
    DateTime ActedAtUtc);

public interface IApprovalRepository
{
    Task<IReadOnlyList<ApprovalWorkflowDto>> GetWorkflowsAsync(CancellationToken cancellationToken);
    Task<ApprovalWorkflow?> GetWorkflowByIdAsync(Guid workflowId, CancellationToken cancellationToken);
    Task<ApprovalWorkflow?> GetActiveDefaultWorkflowAsync(CancellationToken cancellationToken);
    Task ClearDefaultFlagsAsync(Guid? exceptWorkflowId, CancellationToken cancellationToken);
    Task AddWorkflowAsync(ApprovalWorkflow workflow, CancellationToken cancellationToken);

    Task<Invoice?> GetInvoiceForSubmissionAsync(Guid invoiceId, CancellationToken cancellationToken);
    Task<DepartmentSnapshot?> GetDepartmentSnapshotAsync(Guid departmentId, CancellationToken cancellationToken);
    Task AddApprovalStepsAsync(IEnumerable<ApprovalStep> steps, CancellationToken cancellationToken);

    Task<PagedResult<ApprovalStepDto>> GetInboxAsync(
        Guid currentUserId,
        IReadOnlyCollection<string> currentRoles,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PagedResult<ApprovalHistoryItemDto>> GetHistoryAsync(Guid? invoiceId, int page, int pageSize, CancellationToken cancellationToken);
    Task<ApprovalStep?> GetStepWithInvoiceAndSiblingsAsync(Guid stepId, CancellationToken cancellationToken);
    Task AddApprovalActionAsync(ApprovalAction action, CancellationToken cancellationToken);
    Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken);
}
