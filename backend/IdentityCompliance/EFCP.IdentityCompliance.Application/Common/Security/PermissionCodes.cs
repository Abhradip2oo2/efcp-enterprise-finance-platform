namespace EFCP.IdentityCompliance.Application.Common.Security;

public static class PermissionCodes
{
    public const string TenantsManageAll = "tenants.manage_all";
    public const string TenantSettingsManage = "tenant.settings.manage";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string DepartmentsManage = "departments.manage";
    public const string SubscriptionsManage = "subscriptions.manage";
    public const string AuditRead = "audit.read";
    public const string NotificationsRead = "notifications.read";

    public const string VendorsCreate = "vendors.create";
    public const string VendorsUpdate = "vendors.update";
    public const string VendorsVerify = "vendors.verify";
    public const string VendorsRead = "vendors.read";

    public const string InvoicesCreate = "invoices.create";
    public const string InvoicesSubmit = "invoices.submit";
    public const string InvoicesRead = "invoices.read";
    public const string InvoicesApprove = "invoices.approve";

    public const string PaymentsRecord = "payments.record";
    public const string ReportsRead = "reports.read";
    public const string ReportsExport = "reports.export";
    public const string DocumentsUpload = "documents.upload";
    public const string DocumentsRead = "documents.read";
}
