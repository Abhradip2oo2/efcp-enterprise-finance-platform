using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Domain.Enums;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EFCP.FinanceInvoice.Infrastructure.Jobs;

/// <summary>
/// Recurring Hangfire job checking active approval steps past their SLA deadline.
/// </summary>
public sealed class ApprovalEscalationJob
{
    private readonly FinanceDbContext _db;
    private readonly IDateTimeProvider _dateTime;
    private readonly ILogger<ApprovalEscalationJob> _logger;

    public ApprovalEscalationJob(
        FinanceDbContext db,
        IDateTimeProvider dateTime,
        ILogger<ApprovalEscalationJob> logger)
    {
        _db = db;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task CheckOverdueApprovalsAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTime.UtcNow;
        var overdueSteps = await _db.ApprovalSteps
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.Status == ApprovalStepStatus.Active && s.DueAtUtc.HasValue && s.DueAtUtc.Value < utcNow)
            .Select(s => new { s.Id, s.TenantId, s.InvoiceId, s.RequiredRoleName, s.DueAtUtc })
            .ToListAsync(cancellationToken);

        foreach (var step in overdueSteps)
        {
            _logger.LogWarning(
                "Approval SLA breached for Tenant {TenantId}, Invoice {InvoiceId}, Step {StepId} ({Role}), DueAtUtc {DueAtUtc}",
                step.TenantId, step.InvoiceId, step.Id, step.RequiredRoleName, step.DueAtUtc);
        }
    }
}
