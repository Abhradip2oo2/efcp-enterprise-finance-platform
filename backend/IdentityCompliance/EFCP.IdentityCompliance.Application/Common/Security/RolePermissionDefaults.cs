using EFCP.IdentityCompliance.Application.Common.Security;

namespace EFCP.IdentityCompliance.Application.Common.Security;

public static class RolePermissionDefaults
{
    public static IReadOnlyDictionary<string, string[]> TenantRoleMap { get; } =
        new Dictionary<string, string[]>
        {
            [SystemRoles.OrganizationAdmin] =
            [
                PermissionCodes.TenantSettingsManage,
                PermissionCodes.UsersManage,
                PermissionCodes.RolesManage,
                PermissionCodes.DepartmentsManage,
                PermissionCodes.SubscriptionsManage,
                PermissionCodes.AuditRead,
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsCreate,
                PermissionCodes.VendorsUpdate,
                PermissionCodes.VendorsVerify,
                PermissionCodes.VendorsRead,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesSubmit,
                PermissionCodes.InvoicesRead,
                PermissionCodes.InvoicesApprove,
                PermissionCodes.ReportsRead,
                PermissionCodes.ReportsExport,
                PermissionCodes.DocumentsUpload,
                PermissionCodes.DocumentsRead
            ],
            [SystemRoles.FinanceManager] =
            [
                PermissionCodes.AuditRead,
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsCreate,
                PermissionCodes.VendorsUpdate,
                PermissionCodes.VendorsVerify,
                PermissionCodes.VendorsRead,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesSubmit,
                PermissionCodes.InvoicesRead,
                PermissionCodes.InvoicesApprove,
                PermissionCodes.PaymentsRecord,
                PermissionCodes.ReportsRead,
                PermissionCodes.ReportsExport,
                PermissionCodes.DocumentsUpload,
                PermissionCodes.DocumentsRead
            ],
            [SystemRoles.DepartmentManager] =
            [
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsRead,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesSubmit,
                PermissionCodes.InvoicesRead,
                PermissionCodes.InvoicesApprove,
                PermissionCodes.ReportsRead,
                PermissionCodes.DocumentsUpload,
                PermissionCodes.DocumentsRead
            ],
            [SystemRoles.Employee] =
            [
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsRead,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesSubmit,
                PermissionCodes.InvoicesRead,
                PermissionCodes.DocumentsUpload,
                PermissionCodes.DocumentsRead
            ],
            [SystemRoles.Auditor] =
            [
                PermissionCodes.AuditRead,
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsRead,
                PermissionCodes.InvoicesRead,
                PermissionCodes.ReportsRead,
                PermissionCodes.ReportsExport,
                PermissionCodes.DocumentsRead
            ],
            [SystemRoles.Vendor] =
            [
                PermissionCodes.NotificationsRead,
                PermissionCodes.VendorsRead,
                PermissionCodes.VendorsUpdate,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesSubmit,
                PermissionCodes.InvoicesRead,
                PermissionCodes.DocumentsUpload,
                PermissionCodes.DocumentsRead
            ]
        };
}
