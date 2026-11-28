using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Enums;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class TenantSubscription : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid PlanId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTime? TrialEndsAtUtc { get; private set; }
    public DateTime CurrentPeriodStartUtc { get; private set; }
    public DateTime CurrentPeriodEndUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Tenant? Tenant { get; private set; }
    public SubscriptionPlan? Plan { get; private set; }

    private TenantSubscription() { }

    public TenantSubscription(
        Guid tenantId,
        Guid planId,
        SubscriptionStatus status,
        DateTime currentPeriodStartUtc,
        DateTime currentPeriodEndUtc,
        DateTime? trialEndsAtUtc = null)
    {
        if (tenantId == Guid.Empty || planId == Guid.Empty)
            throw new DomainException("subscription.invalid_ids", "TenantId and PlanId are required.");

        TenantId = tenantId;
        PlanId = planId;
        Status = status;
        CurrentPeriodStartUtc = currentPeriodStartUtc;
        CurrentPeriodEndUtc = currentPeriodEndUtc;
        TrialEndsAtUtc = trialEndsAtUtc;
    }

    public void ChangePlan(Guid newPlanId, SubscriptionStatus status, DateTime periodStartUtc, DateTime periodEndUtc)
    {
        PlanId = newPlanId;
        Status = status;
        CurrentPeriodStartUtc = periodStartUtc;
        CurrentPeriodEndUtc = periodEndUtc;
    }
}
