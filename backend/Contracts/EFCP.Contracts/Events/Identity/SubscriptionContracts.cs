namespace EFCP.Contracts.Events.Identity;

public sealed record SubscriptionUpdatedV1(
    Guid TenantId,
    string GstStateCode,
    string Currency,
    string PlanCode,
    string SubscriptionStatus,
    int MaxMonthlyInvoices,
    bool AdvancedWorkflowEnabled);

public sealed record TenantEntitlementDto(
    Guid TenantId,
    string GstStateCode,
    string Currency,
    string PlanCode,
    string SubscriptionStatus,
    int MaxUsers,
    int MaxMonthlyInvoices,
    int MaxStorageMb,
    bool AdvancedWorkflowEnabled);
