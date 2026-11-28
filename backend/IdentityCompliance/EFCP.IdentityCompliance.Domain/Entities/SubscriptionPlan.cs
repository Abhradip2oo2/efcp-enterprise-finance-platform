using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal MonthlyPrice { get; private set; }
    public int MaxUsers { get; private set; }
    public int MaxMonthlyInvoices { get; private set; }
    public int MaxStorageMb { get; private set; }
    public bool AdvancedWorkflowEnabled { get; private set; }
    public bool IsActive { get; private set; } = true;

    private SubscriptionPlan() { }

    public SubscriptionPlan(
        Guid id,
        string code,
        string name,
        decimal monthlyPrice,
        int maxUsers,
        int maxMonthlyInvoices,
        int maxStorageMb,
        bool advancedWorkflowEnabled)
    {
        Id = id;
        Code = code;
        Name = name;
        MonthlyPrice = monthlyPrice;
        MaxUsers = maxUsers;
        MaxMonthlyInvoices = maxMonthlyInvoices;
        MaxStorageMb = maxStorageMb;
        AdvancedWorkflowEnabled = advancedWorkflowEnabled;
        IsActive = true;
    }
}
