namespace EFCP.IdentityCompliance.Application.Common.Security;

public static class SystemRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string OrganizationAdmin = "OrganizationAdmin";
    public const string FinanceManager = "FinanceManager";
    public const string DepartmentManager = "DepartmentManager";
    public const string Employee = "Employee";
    public const string Auditor = "Auditor";
    public const string Vendor = "Vendor";

    public static readonly IReadOnlyList<string> All =
    [
        SuperAdmin,
        OrganizationAdmin,
        FinanceManager,
        DepartmentManager,
        Employee,
        Auditor,
        Vendor
    ];
}
