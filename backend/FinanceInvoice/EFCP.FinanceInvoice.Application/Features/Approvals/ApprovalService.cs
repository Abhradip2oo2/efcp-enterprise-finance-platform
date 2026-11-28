using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Application.Features.Approvals;

public interface IApprovalService
{
    Task<IReadOnlyList<ApprovalWorkflowDto>> GetWorkflowsAsync(CancellationToken cancellationToken);
    Task<ApprovalWorkflowDto> CreateWorkflowAsync(SaveApprovalWorkflowRequest request, CancellationToken cancellationToken);
    Task<ApprovalWorkflowDto> UpdateWorkflowAsync(Guid workflowId, SaveApprovalWorkflowRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<ApprovalStepDto>> SubmitInvoiceAsync(Guid invoiceId, string correlationId, CancellationToken cancellationToken);
    Task<PagedResult<ApprovalStepDto>> GetInboxAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<PagedResult<ApprovalHistoryItemDto>> GetHistoryAsync(Guid? invoiceId, int page, int pageSize, CancellationToken cancellationToken);
    Task ActOnStepAsync(Guid stepId, ApprovalDecision decision, string? comment, string correlationId, CancellationToken cancellationToken);
    Task DelegateStepAsync(Guid stepId, DelegateApprovalRequest request, CancellationToken cancellationToken);
}

public sealed class ApprovalService : IApprovalService
{
    private readonly IApprovalRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public ApprovalService(
        IApprovalRepository repository,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<ApprovalWorkflowDto>> GetWorkflowsAsync(CancellationToken cancellationToken) =>
        _repository.GetWorkflowsAsync(cancellationToken);

    public async Task<ApprovalWorkflowDto> CreateWorkflowAsync(SaveApprovalWorkflowRequest request, CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        if (request.IsDefault)
            await _repository.ClearDefaultFlagsAsync(null, cancellationToken);

        var workflow = new ApprovalWorkflow(tenantId, request.Name, request.IsDefault);
        workflow.Update(request.Name, request.IsDefault, request.IsActive);

        foreach (var r in request.Rules.OrderBy(x => x.StepOrder))
        {
            workflow.Rules.Add(new ApprovalRule(
                tenantId,
                workflow.Id,
                r.StepOrder,
                r.MinAmount,
                r.MaxAmount,
                r.DepartmentId,
                r.RequiredRoleName,
                r.SlaHours,
                r.IsParallelGroup));
        }

        await _repository.AddWorkflowAsync(workflow, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapWorkflow(workflow);
    }

    public async Task<ApprovalWorkflowDto> UpdateWorkflowAsync(Guid workflowId, SaveApprovalWorkflowRequest request, CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var workflow = await _repository.GetWorkflowByIdAsync(workflowId, cancellationToken)
            ?? throw new KeyNotFoundException("Approval workflow not found.");

        if (request.IsDefault)
            await _repository.ClearDefaultFlagsAsync(workflow.Id, cancellationToken);

        workflow.Update(request.Name, request.IsDefault, request.IsActive);
        workflow.Rules.Clear();

        foreach (var r in request.Rules.OrderBy(x => x.StepOrder))
        {
            workflow.Rules.Add(new ApprovalRule(
                tenantId,
                workflow.Id,
                r.StepOrder,
                r.MinAmount,
                r.MaxAmount,
                r.DepartmentId,
                r.RequiredRoleName,
                r.SlaHours,
                r.IsParallelGroup));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapWorkflow(workflow);
    }

    public async Task<IReadOnlyList<ApprovalStepDto>> SubmitInvoiceAsync(
        Guid invoiceId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        var invoice = await _repository.GetInvoiceForSubmissionAsync(invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException("Invoice not found.");

        if (invoice.Vendor is null || !invoice.Vendor.IsActive || invoice.Vendor.VerificationStatus != VendorVerificationStatus.Verified)
            throw new DomainException("vendor.not_verified", "Vendor must be active and verified before submitting an invoice.");

        var utcNow = _dateTime.UtcNow;
        invoice.Submit(userId, utcNow);

        // Cancel any stale steps from a prior ChangesRequested cycle
        foreach (var oldStep in invoice.ApprovalSteps)
            oldStep.Cancel();

        var workflow = await _repository.GetActiveDefaultWorkflowAsync(cancellationToken);
        var matchingRules = workflow is null
            ? new List<ApprovalRule>()
            : workflow.Rules
                .Where(r => r.Matches(invoice.GrandTotal, invoice.DepartmentId))
                .OrderBy(r => r.StepOrder)
                .ToList();

        if (matchingRules.Count == 0)
        {
            invoice.MarkApproved();
            await EnqueueEventAsync(tenantId, FinanceEventTypes.InvoiceApprovedV1,
                new InvoiceApprovedV1(invoice.Id, tenantId, invoice.InvoiceNumber, invoice.GrandTotal, userId),
                correlationId, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return [];
        }

        Guid? deptManagerUserId = null;
        if (invoice.DepartmentId.HasValue)
        {
            var dept = await _repository.GetDepartmentSnapshotAsync(invoice.DepartmentId.Value, cancellationToken);
            deptManagerUserId = dept?.ManagerUserId;
        }

        invoice.MoveToPendingApproval();
        var generatedSteps = new List<ApprovalStep>(matchingRules.Count);

        foreach (var rule in matchingRules)
        {
            Guid? assignedUserId = string.Equals(rule.RequiredRoleName, "DepartmentManager", StringComparison.OrdinalIgnoreCase)
                ? deptManagerUserId
                : null;

            generatedSteps.Add(new ApprovalStep(
                tenantId,
                invoice.Id,
                rule.StepOrder,
                rule.RequiredRoleName,
                assignedUserId,
                rule.IsParallelGroup,
                utcNow.AddHours(rule.SlaHours)));
        }

        // Activate first StepOrder (and all parallel steps sharing that lowest StepOrder)
        var firstOrder = generatedSteps.Min(s => s.StepOrder);
        foreach (var step in generatedSteps.Where(s => s.StepOrder == firstOrder))
            step.Activate();

        await _repository.AddApprovalStepsAsync(generatedSteps, cancellationToken);

        var firstActive = generatedSteps.First(s => s.Status == ApprovalStepStatus.Active);
        await EnqueueEventAsync(tenantId, FinanceEventTypes.InvoiceSubmittedV1,
            new InvoiceSubmittedV1(
                invoice.Id,
                tenantId,
                invoice.InvoiceNumber,
                invoice.GrandTotal,
                userId,
                firstActive.RequiredRoleName,
                firstActive.AssignedUserId),
            correlationId, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return generatedSteps.Select(s => new ApprovalStepDto(
            s.Id,
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.Vendor.LegalName,
            invoice.GrandTotal,
            invoice.Currency,
            s.StepOrder,
            s.RequiredRoleName,
            s.AssignedUserId,
            s.DelegatedToUserId,
            s.IsParallelGroup,
            s.Status.ToString(),
            s.DueAtUtc)).ToList();
    }

    public Task<PagedResult<ApprovalStepDto>> GetInboxAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");
        return _repository.GetInboxAsync(userId, _currentUser.Roles, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), cancellationToken);
    }

    public Task<PagedResult<ApprovalHistoryItemDto>> GetHistoryAsync(Guid? invoiceId, int page, int pageSize, CancellationToken cancellationToken) =>
        _repository.GetHistoryAsync(invoiceId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), cancellationToken);

    public async Task ActOnStepAsync(
        Guid stepId,
        ApprovalDecision decision,
        string? comment,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        var step = await _repository.GetStepWithInvoiceAndSiblingsAsync(stepId, cancellationToken)
            ?? throw new KeyNotFoundException("Approval step not found.");

        EnsureCanActOnStep(step, userId);

        var utcNow = _dateTime.UtcNow;
        step.Complete(decision);
        await _repository.AddApprovalActionAsync(
            new ApprovalAction(tenantId, step.Id, userId, decision, comment, utcNow),
            cancellationToken);

        var invoice = step.Invoice!;

        if (decision == ApprovalDecision.Reject)
        {
            if (string.IsNullOrWhiteSpace(comment))
                throw new DomainException("approval.comment_required", "A comment is required when rejecting an invoice.");

            foreach (var other in invoice.ApprovalSteps.Where(s => s.Id != step.Id))
                other.Cancel();

            invoice.MarkRejected(comment);
            await EnqueueEventAsync(tenantId, FinanceEventTypes.InvoiceRejectedV1,
                new InvoiceRejectedV1(invoice.Id, tenantId, invoice.InvoiceNumber, userId, comment),
                correlationId, cancellationToken);
        }
        else if (decision == ApprovalDecision.RequestChanges)
        {
            if (string.IsNullOrWhiteSpace(comment))
                throw new DomainException("approval.comment_required", "A comment is required when requesting changes.");

            foreach (var other in invoice.ApprovalSteps.Where(s => s.Id != step.Id))
                other.Cancel();

            invoice.RequestChanges(comment);
            await EnqueueEventAsync(tenantId, FinanceEventTypes.InvoiceChangesRequestedV1,
                new InvoiceChangesRequestedV1(invoice.Id, tenantId, invoice.InvoiceNumber, userId, comment),
                correlationId, cancellationToken);
        }
        else
        {
            // Check if any parallel step in current StepOrder is still Active
            var hasRemainingActiveInSameOrder = invoice.ApprovalSteps
                .Any(s => s.StepOrder == step.StepOrder && s.Status == ApprovalStepStatus.Active);

            if (!hasRemainingActiveInSameOrder)
            {
                var pendingOrders = invoice.ApprovalSteps
                    .Where(s => s.Status == ApprovalStepStatus.Pending)
                    .OrderBy(s => s.StepOrder)
                    .ToList();

                if (pendingOrders.Count > 0)
                {
                    var nextOrder = pendingOrders.First().StepOrder;
                    foreach (var nextStep in pendingOrders.Where(s => s.StepOrder == nextOrder))
                        nextStep.Activate();
                }
                else
                {
                    invoice.MarkApproved();
                    await EnqueueEventAsync(tenantId, FinanceEventTypes.InvoiceApprovedV1,
                        new InvoiceApprovedV1(invoice.Id, tenantId, invoice.InvoiceNumber, invoice.GrandTotal, userId),
                        correlationId, cancellationToken);
                }
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DelegateStepAsync(Guid stepId, DelegateApprovalRequest request, CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        var step = await _repository.GetStepWithInvoiceAndSiblingsAsync(stepId, cancellationToken)
            ?? throw new KeyNotFoundException("Approval step not found.");

        EnsureCanActOnStep(step, userId);
        step.DelegateTo(request.DelegateToUserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureCanActOnStep(ApprovalStep step, Guid userId)
    {
        var isDelegatedToMe = step.DelegatedToUserId == userId;
        var isAssignedToMe = step.AssignedUserId == userId;
        var hasRole = _currentUser.Roles.Contains(step.RequiredRoleName, StringComparer.OrdinalIgnoreCase);

        // If step is explicitly assigned to a specific user (and not delegated), require that user or OrganizationAdmin override
        var isOrgAdmin = _currentUser.Roles.Contains("OrganizationAdmin", StringComparer.OrdinalIgnoreCase);

        if (isDelegatedToMe)
            return;

        if (step.AssignedUserId.HasValue && !isAssignedToMe && !isOrgAdmin)
            throw new DomainException("approval.not_assigned", "This approval step is assigned to another approver.");

        if (!hasRole && !isOrgAdmin)
            throw new DomainException("approval.role_mismatch", $"Role '{step.RequiredRoleName}' is required to act on this step.");
    }

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");

    private Task EnqueueEventAsync<T>(Guid tenantId, string eventType, T data, string correlationId, CancellationToken cancellationToken)
    {
        var utcNow = _dateTime.UtcNow;
        var envelope = new IntegrationEventEnvelope<T>(
            Guid.NewGuid(),
            eventType,
            utcNow,
            tenantId,
            _currentUser.UserId,
            correlationId,
            1,
            data);

        return _repository.AddOutboxMessageAsync(
            new OutboxMessage(eventType, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);
    }

    private static ApprovalWorkflowDto MapWorkflow(ApprovalWorkflow w) =>
        new(
            w.Id,
            w.Name,
            w.IsDefault,
            w.IsActive,
            w.Rules.OrderBy(r => r.StepOrder).Select(r => new ApprovalRuleDto(
                r.Id, r.StepOrder, r.MinAmount, r.MaxAmount, r.DepartmentId, r.RequiredRoleName, r.SlaHours, r.IsParallelGroup)).ToList());
}
