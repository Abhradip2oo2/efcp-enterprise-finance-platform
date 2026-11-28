namespace EFCP.FinanceInvoice.Application.Common.Security;

public static class PermissionCodes
{
    public const string TenantSettingsManage = "tenant.settings.manage";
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
