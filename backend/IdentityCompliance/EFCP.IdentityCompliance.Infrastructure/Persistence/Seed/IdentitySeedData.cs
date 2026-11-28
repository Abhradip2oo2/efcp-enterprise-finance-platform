using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence.Seed;

public static class IdentitySeedData
{
    public static readonly Guid FreeTrialPlanId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid ProPlanId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid EnterprisePlanId = Guid.Parse("11111111-1111-1111-1111-111111111103");

    private static readonly (Guid Id, string Code, string Module, string Description)[] DefaultPermissions =
    [
        (Guid.Parse("22222222-2222-2222-2222-222222220001"), PermissionCodes.TenantsManageAll, "Tenants", "Manage all platform tenants"),
        (Guid.Parse("22222222-2222-2222-2222-222222220002"), PermissionCodes.TenantSettingsManage, "Tenants", "Manage current tenant settings"),
        (Guid.Parse("22222222-2222-2222-2222-222222220003"), PermissionCodes.UsersManage, "Users", "Create, update, and deactivate tenant users"),
        (Guid.Parse("22222222-2222-2222-2222-222222220004"), PermissionCodes.RolesManage, "RBAC", "Manage roles and role-permission assignments"),
        (Guid.Parse("22222222-2222-2222-2222-222222220005"), PermissionCodes.DepartmentsManage, "Departments", "Create and update departments"),
        (Guid.Parse("22222222-2222-2222-2222-222222220006"), PermissionCodes.SubscriptionsManage, "Subscriptions", "Manage tenant subscription plans"),
        (Guid.Parse("22222222-2222-2222-2222-222222220007"), PermissionCodes.AuditRead, "Compliance", "Search and view audit logs"),
        (Guid.Parse("22222222-2222-2222-2222-222222220008"), PermissionCodes.NotificationsRead, "Notifications", "Read and acknowledge notifications"),
        (Guid.Parse("22222222-2222-2222-2222-222222220009"), PermissionCodes.VendorsCreate, "Vendors", "Register new vendors"),
        (Guid.Parse("22222222-2222-2222-2222-222222220010"), PermissionCodes.VendorsUpdate, "Vendors", "Update vendor profiles"),
        (Guid.Parse("22222222-2222-2222-2222-222222220011"), PermissionCodes.VendorsVerify, "Vendors", "Verify and activate/deactivate vendors"),
        (Guid.Parse("22222222-2222-2222-2222-222222220012"), PermissionCodes.VendorsRead, "Vendors", "View vendor records"),
        (Guid.Parse("22222222-2222-2222-2222-222222220013"), PermissionCodes.InvoicesCreate, "Invoices", "Create and edit draft invoices"),
        (Guid.Parse("22222222-2222-2222-2222-222222220014"), PermissionCodes.InvoicesSubmit, "Invoices", "Submit invoices for approval"),
        (Guid.Parse("22222222-2222-2222-2222-222222220015"), PermissionCodes.InvoicesRead, "Invoices", "View invoices"),
        (Guid.Parse("22222222-2222-2222-2222-222222220016"), PermissionCodes.InvoicesApprove, "Approvals", "Approve, reject, or request changes on invoices"),
        (Guid.Parse("22222222-2222-2222-2222-222222220017"), PermissionCodes.PaymentsRecord, "Payments", "Record invoice payments"),
        (Guid.Parse("22222222-2222-2222-2222-222222220018"), PermissionCodes.ReportsRead, "Reports", "View financial reports and analytics"),
        (Guid.Parse("22222222-2222-2222-2222-222222220019"), PermissionCodes.ReportsExport, "Reports", "Export financial reports to Excel and PDF"),
        (Guid.Parse("22222222-2222-2222-2222-222222220020"), PermissionCodes.DocumentsUpload, "Documents", "Upload invoice and vendor documents"),
        (Guid.Parse("22222222-2222-2222-2222-222222220021"), PermissionCodes.DocumentsRead, "Documents", "Download and view documents")
    ];

    public static async Task SeedCatalogAsync(IdentityDbContext db, CancellationToken cancellationToken = default)
    {
        var existingCodes = await db.Permissions.Select(p => p.Code).ToListAsync(cancellationToken);
        var missingPermissions = DefaultPermissions
            .Where(p => !existingCodes.Contains(p.Code))
            .Select(p => new Permission(p.Id, p.Code, p.Module, p.Description))
            .ToList();

        if (missingPermissions.Count > 0)
            await db.Permissions.AddRangeAsync(missingPermissions, cancellationToken);

        var existingPlans = await db.SubscriptionPlans.Select(p => p.Code).ToListAsync(cancellationToken);
        var seedPlans = new[]
        {
            new SubscriptionPlan(FreeTrialPlanId, "FREE_TRIAL", "14-Day Trial", 0m, 10, 50, 500, false),
            new SubscriptionPlan(ProPlanId, "PRO", "Business Pro", 4999m, 100, 1000, 10240, true),
            new SubscriptionPlan(EnterprisePlanId, "ENTERPRISE", "Enterprise Compliance", 19999m, 10000, 100000, 102400, true)
        };

        var missingPlans = seedPlans.Where(p => !existingPlans.Contains(p.Code)).ToList();
        if (missingPlans.Count > 0)
            await db.SubscriptionPlans.AddRangeAsync(missingPlans, cancellationToken);

        if (missingPermissions.Count > 0 || missingPlans.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
