namespace EFCP.FinanceInvoice.Domain.Entities;

/// <summary>
/// Read-only projection of Identity Service tenant &amp; subscription entitlements, updated asynchronously via RabbitMQ.
/// </summary>
public class TenantEntitlementSnapshot
{
    public Guid TenantId { get; private set; }
    public string GstStateCode { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "INR";
    public string PlanCode { get; private set; } = string.Empty;
    public string SubscriptionStatus { get; private set; } = string.Empty;
    public int MaxMonthlyInvoices { get; private set; }
    public bool AdvancedWorkflowEnabled { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private TenantEntitlementSnapshot() { }

    public TenantEntitlementSnapshot(
        Guid tenantId,
        string gstStateCode,
        string currency,
        string planCode,
        string subscriptionStatus,
        int maxMonthlyInvoices,
        bool advancedWorkflowEnabled,
        DateTime updatedAtUtc)
    {
        TenantId = tenantId;
        GstStateCode = gstStateCode;
        Currency = currency;
        PlanCode = planCode;
        SubscriptionStatus = subscriptionStatus;
        MaxMonthlyInvoices = maxMonthlyInvoices;
        AdvancedWorkflowEnabled = advancedWorkflowEnabled;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Update(
        string gstStateCode,
        string currency,
        string planCode,
        string subscriptionStatus,
        int maxMonthlyInvoices,
        bool advancedWorkflowEnabled,
        DateTime updatedAtUtc)
    {
        GstStateCode = gstStateCode;
        Currency = currency;
        PlanCode = planCode;
        SubscriptionStatus = subscriptionStatus;
        MaxMonthlyInvoices = maxMonthlyInvoices;
        AdvancedWorkflowEnabled = advancedWorkflowEnabled;
        UpdatedAtUtc = updatedAtUtc;
    }
}
