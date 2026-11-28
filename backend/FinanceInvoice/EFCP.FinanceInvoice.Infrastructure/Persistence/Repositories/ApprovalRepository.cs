using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Repositories;

public sealed class ApprovalRepository : IApprovalRepository
{
    private readonly FinanceDbContext _db;

    public ApprovalRepository(FinanceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ApprovalWorkflowDto>> GetWorkflowsAsync(CancellationToken cancellationToken) =>
        await _db.ApprovalWorkflows
            .AsNoTracking()
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Name)
            .Select(w => new ApprovalWorkflowDto(
                w.Id,
                w.Name,
                w.IsDefault,
                w.IsActive,
                w.Rules.OrderBy(r => r.StepOrder).Select(r => new ApprovalRuleDto(
                    r.Id, r.StepOrder, r.MinAmount, r.MaxAmount, r.DepartmentId, r.RequiredRoleName, r.SlaHours, r.IsParallelGroup)).ToList()))
            .ToListAsync(cancellationToken);

    public Task<ApprovalWorkflow?> GetWorkflowByIdAsync(Guid workflowId, CancellationToken cancellationToken) =>
        _db.ApprovalWorkflows.Include(w => w.Rules).FirstOrDefaultAsync(w => w.Id == workflowId, cancellationToken);

    public Task<ApprovalWorkflow?> GetActiveDefaultWorkflowAsync(CancellationToken cancellationToken) =>
        _db.ApprovalWorkflows.Include(w => w.Rules)
            .Where(w => w.IsActive && w.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task ClearDefaultFlagsAsync(Guid? exceptWorkflowId, CancellationToken cancellationToken)
    {
        var defaults = await _db.ApprovalWorkflows
            .Where(w => w.IsDefault && (!exceptWorkflowId.HasValue || w.Id != exceptWorkflowId.Value))
            .ToListAsync(cancellationToken);

        foreach (var wf in defaults)
            wf.Update(wf.Name, isDefault: false, wf.IsActive);
    }

    public Task AddWorkflowAsync(ApprovalWorkflow workflow, CancellationToken cancellationToken) =>
        _db.ApprovalWorkflows.AddAsync(workflow, cancellationToken).AsTask();

    public Task<Invoice?> GetInvoiceForSubmissionAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Items)
            .Include(i => i.ApprovalSteps)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken);

    public Task<DepartmentSnapshot?> GetDepartmentSnapshotAsync(Guid departmentId, CancellationToken cancellationToken) =>
        _db.DepartmentSnapshots.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, cancellationToken);

    public Task AddApprovalStepsAsync(IEnumerable<ApprovalStep> steps, CancellationToken cancellationToken) =>
        _db.ApprovalSteps.AddRangeAsync(steps, cancellationToken);

    public async Task<PagedResult<ApprovalStepDto>> GetInboxAsync(
        Guid currentUserId,
        IReadOnlyCollection<string> currentRoles,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var lowerRoles = currentRoles.Select(r => r.ToLowerInvariant()).ToArray();
        var isOrgAdmin = lowerRoles.Contains("organizationadmin");

        var q = _db.ApprovalSteps
            .AsNoTracking()
            .Where(s => s.Status == ApprovalStepStatus.Active &&
                        (s.DelegatedToUserId == currentUserId ||
                         isOrgAdmin ||
                         ((!s.AssignedUserId.HasValue || s.AssignedUserId == currentUserId) &&
                          lowerRoles.Contains(s.RequiredRoleName.ToLower()))));

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(s => s.DueAtUtc)
            .ThenBy(s => s.StepOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ApprovalStepDto(
                s.Id,
                s.InvoiceId,
                s.Invoice!.InvoiceNumber,
                s.Invoice.Vendor!.LegalName,
                s.Invoice.GrandTotal,
                s.Invoice.Currency,
                s.StepOrder,
                s.RequiredRoleName,
                s.AssignedUserId,
                s.DelegatedToUserId,
                s.IsParallelGroup,
                s.Status.ToString(),
                s.DueAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ApprovalStepDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<ApprovalHistoryItemDto>> GetHistoryAsync(
        Guid? invoiceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var q = _db.ApprovalActions.AsNoTracking();
        if (invoiceId.HasValue)
            q = q.Where(a => a.ApprovalStep!.InvoiceId == invoiceId.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(a => a.ActedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ApprovalHistoryItemDto(
                a.Id,
                a.ApprovalStepId,
                a.ApprovalStep!.InvoiceId,
                a.ApprovalStep.Invoice!.InvoiceNumber,
                a.ApprovalStep.StepOrder,
                a.ActorUserId,
                a.Decision.ToString(),
                a.Comment,
                a.ActedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ApprovalHistoryItemDto>(items, page, pageSize, total);
    }

    public Task<ApprovalStep?> GetStepWithInvoiceAndSiblingsAsync(Guid stepId, CancellationToken cancellationToken) =>
        _db.ApprovalSteps
            .Include(s => s.Invoice!)
                .ThenInclude(i => i.ApprovalSteps)
            .FirstOrDefaultAsync(s => s.Id == stepId, cancellationToken);

    public Task AddApprovalActionAsync(ApprovalAction action, CancellationToken cancellationToken) =>
        _db.ApprovalActions.AddAsync(action, cancellationToken).AsTask();

    public Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken) =>
        _db.OutboxMessages.AddAsync(message, cancellationToken).AsTask();
}
