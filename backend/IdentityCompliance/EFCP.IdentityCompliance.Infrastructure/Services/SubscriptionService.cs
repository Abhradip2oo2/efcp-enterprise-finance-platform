using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Identity;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Features.Subscriptions;
using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Services;

public sealed class SubscriptionService : ISubscriptionService
{
    private readonly Persistence.IdentityDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;

    public SubscriptionService(
        Persistence.IdentityDbContext db,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken cancellationToken) =>
        await _db.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.MonthlyPrice)
            .Select(p => new SubscriptionPlanDto(
                p.Id, p.Code, p.Name, p.MonthlyPrice, p.MaxUsers, p.MaxMonthlyInvoices, p.MaxStorageMb, p.AdvancedWorkflowEnabled))
            .ToListAsync(cancellationToken);

    public async Task<TenantSubscriptionDto> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var sub = await _db.TenantSubscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.CurrentPeriodEndUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Active subscription not found.");

        return Map(sub);
    }

    public async Task<TenantSubscriptionDto> ChangePlanAsync(
        ChangeSubscriptionPlanRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var normalizedCode = request.PlanCode.Trim().ToUpperInvariant();

        var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Code == normalizedCode && p.IsActive, cancellationToken)
            ?? throw new DomainException("subscription.plan_not_found", $"Subscription plan '{normalizedCode}' does not exist.");

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException("Tenant not found.");

        var sub = await _db.TenantSubscriptions
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.CurrentPeriodEndUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Tenant subscription not found.");

        var before = new { PlanCode = sub.Plan?.Code, Status = sub.Status.ToString() };
        var utcNow = _dateTime.UtcNow;
        var newStatus = plan.Code == "FREE_TRIAL" ? SubscriptionStatus.Trialing : SubscriptionStatus.Active;
        sub.ChangePlan(plan.Id, newStatus, utcNow, utcNow.AddMonths(1));

        await _db.AuditLogs.AddAsync(new AuditLog(
            tenantId,
            _currentUser.UserId,
            "IdentityCompliance",
            "SubscriptionPlanChanged",
            nameof(TenantSubscription),
            sub.Id.ToString(),
            JsonSerializer.Serialize(before),
            JsonSerializer.Serialize(new { PlanCode = plan.Code, Status = newStatus.ToString() }),
            correlationId,
            utcNow), cancellationToken);

        var envelope = new IntegrationEventEnvelope<SubscriptionUpdatedV1>(
            Guid.NewGuid(),
            IdentityEventTypes.SubscriptionUpdatedV1,
            utcNow,
            tenantId,
            _currentUser.UserId,
            correlationId,
            1,
            new SubscriptionUpdatedV1(
                tenantId,
                tenant.GstStateCode,
                tenant.Currency,
                plan.Code,
                newStatus.ToString(),
                plan.MaxMonthlyInvoices,
                plan.AdvancedWorkflowEnabled));

        await _db.OutboxMessages.AddAsync(
            new OutboxMessage(IdentityEventTypes.SubscriptionUpdatedV1, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        var reloaded = await _db.TenantSubscriptions.AsNoTracking().Include(s => s.Plan).FirstAsync(s => s.Id == sub.Id, cancellationToken);
        return Map(reloaded);
    }

    public async Task<TenantEntitlementDto?> GetEntitlementsForTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return null;

        var sub = await _db.TenantSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.CurrentPeriodEndUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (sub?.Plan is null)
            return null;

        return new TenantEntitlementDto(
            tenant.Id,
            tenant.GstStateCode,
            tenant.Currency,
            sub.Plan.Code,
            sub.Status.ToString(),
            sub.Plan.MaxUsers,
            sub.Plan.MaxMonthlyInvoices,
            sub.Plan.MaxStorageMb,
            sub.Plan.AdvancedWorkflowEnabled);
    }

    private static TenantSubscriptionDto Map(TenantSubscription s) =>
        new(
            s.Id,
            s.TenantId,
            s.Plan!.Code,
            s.Plan.Name,
            s.Status.ToString(),
            s.TrialEndsAtUtc,
            s.CurrentPeriodStartUtc,
            s.CurrentPeriodEndUtc,
            s.Plan.MaxUsers,
            s.Plan.MaxMonthlyInvoices,
            s.Plan.MaxStorageMb,
            s.Plan.AdvancedWorkflowEnabled);
}
