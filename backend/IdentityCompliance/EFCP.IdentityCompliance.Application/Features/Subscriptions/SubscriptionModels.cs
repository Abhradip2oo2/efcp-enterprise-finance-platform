using EFCP.Contracts.Events.Identity;

namespace EFCP.IdentityCompliance.Application.Features.Subscriptions;

public sealed record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    decimal MonthlyPrice,
    int MaxUsers,
    int MaxMonthlyInvoices,
    int MaxStorageMb,
    bool AdvancedWorkflowEnabled);

public sealed record TenantSubscriptionDto(
    Guid Id,
    Guid TenantId,
    string PlanCode,
    string PlanName,
    string Status,
    DateTime? TrialEndsAtUtc,
    DateTime CurrentPeriodStartUtc,
    DateTime CurrentPeriodEndUtc,
    int MaxUsers,
    int MaxMonthlyInvoices,
    int MaxStorageMb,
    bool AdvancedWorkflowEnabled);

public sealed record ChangeSubscriptionPlanRequest(string PlanCode);

public interface ISubscriptionService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken cancellationToken);
    Task<TenantSubscriptionDto> GetCurrentAsync(CancellationToken cancellationToken);
    Task<TenantSubscriptionDto> ChangePlanAsync(ChangeSubscriptionPlanRequest request, string correlationId, CancellationToken cancellationToken);
    Task<TenantEntitlementDto?> GetEntitlementsForTenantAsync(Guid tenantId, CancellationToken cancellationToken);
}
