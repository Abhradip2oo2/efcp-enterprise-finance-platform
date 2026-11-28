namespace EFCP.Contracts.Events.Identity;

public static class IdentityEventTypes
{
    public const string TenantCreatedV1 = "identity.tenant.created.v1";
    public const string UserCreatedV1 = "identity.user.created.v1";
    public const string DepartmentUpdatedV1 = "identity.department.updated.v1";
    public const string SubscriptionUpdatedV1 = "identity.subscription.updated.v1";
}

public sealed record TenantCreatedV1(
    Guid TenantId,
    string Name,
    string Slug,
    string GstStateCode,
    string Currency,
    string PlanCode,
    int MaxMonthlyInvoices,
    bool AdvancedWorkflowEnabled);
