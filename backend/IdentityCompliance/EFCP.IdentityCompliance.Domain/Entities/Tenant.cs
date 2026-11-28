using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Enums;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string GstStateCode { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "INR";
    public int FiscalYearStartMonth { get; private set; } = 4;
    public TenantStatus Status { get; private set; } = TenantStatus.Active;
    public byte[] RowVersion { get; private set; } = [];

    public ICollection<User> Users { get; private set; } = new List<User>();
    public ICollection<Department> Departments { get; private set; } = new List<Department>();
    public ICollection<Role> Roles { get; private set; } = new List<Role>();
    public ICollection<TenantSubscription> Subscriptions { get; private set; } = new List<TenantSubscription>();

    private Tenant() { }

    public Tenant(string name, string slug, string gstStateCode, string currency = "INR", int fiscalYearStartMonth = 4)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("tenant.invalid_name", "Organization name is required.");
        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("tenant.invalid_slug", "Organization slug is required.");
        if (string.IsNullOrWhiteSpace(gstStateCode) || gstStateCode.Trim().Length != 2)
            throw new DomainException("tenant.invalid_state_code", "GST state code must be a 2-character code (e.g., 27, 29).");
        if (fiscalYearStartMonth is < 1 or > 12)
            throw new DomainException("tenant.invalid_fiscal_month", "Fiscal year start month must be between 1 and 12.");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        GstStateCode = gstStateCode.Trim().ToUpperInvariant();
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        FiscalYearStartMonth = fiscalYearStartMonth;
        Status = TenantStatus.Active;
    }

    public void UpdateSettings(string name, string gstStateCode, string currency, int fiscalYearStartMonth)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("tenant.invalid_name", "Organization name is required.");
        if (string.IsNullOrWhiteSpace(gstStateCode) || gstStateCode.Trim().Length != 2)
            throw new DomainException("tenant.invalid_state_code", "GST state code must be a 2-character code.");
        if (fiscalYearStartMonth is < 1 or > 12)
            throw new DomainException("tenant.invalid_fiscal_month", "Fiscal year start month must be between 1 and 12.");

        Name = name.Trim();
        GstStateCode = gstStateCode.Trim().ToUpperInvariant();
        Currency = currency.Trim().ToUpperInvariant();
        FiscalYearStartMonth = fiscalYearStartMonth;
    }

    public void ChangeStatus(TenantStatus newStatus)
    {
        if (Status == TenantStatus.Deactivated && newStatus != TenantStatus.Active)
            throw new DomainException("tenant.invalid_transition", "Deactivated tenant can only be reactivated.");
        Status = newStatus;
    }
}
