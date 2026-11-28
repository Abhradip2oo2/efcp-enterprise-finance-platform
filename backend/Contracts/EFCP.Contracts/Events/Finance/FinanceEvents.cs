namespace EFCP.Contracts.Events.Finance;

public static class FinanceEventTypes
{
    public const string VendorRegisteredV1 = "finance.vendor.registered.v1";
    public const string InvoiceSubmittedV1 = "finance.invoice.submitted.v1";
    public const string InvoiceApprovedV1 = "finance.invoice.approved.v1";
    public const string InvoiceRejectedV1 = "finance.invoice.rejected.v1";
    public const string InvoiceChangesRequestedV1 = "finance.invoice.changes_requested.v1";
    public const string InvoiceCancelledV1 = "finance.invoice.cancelled.v1";
    public const string InvoicePaidV1 = "finance.invoice.paid.v1";
}

public sealed record VendorRegisteredV1(
    Guid VendorId,
    Guid TenantId,
    string LegalName,
    string Gstin,
    string StateCode);

public sealed record InvoiceSubmittedV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    decimal GrandTotal,
    Guid SubmittedByUserId,
    string? NextApproverRole,
    Guid? AssignedUserId);

public sealed record InvoiceApprovedV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    decimal GrandTotal,
    Guid ApprovedByUserId);

public sealed record InvoiceRejectedV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    Guid RejectedByUserId,
    string Reason);

public sealed record InvoiceChangesRequestedV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    Guid RequestedByUserId,
    string Comment);

public sealed record InvoiceCancelledV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    Guid CancelledByUserId);

public sealed record InvoicePaidV1(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    decimal Amount,
    string PaymentReference,
    DateTime PaidAtUtc);
