namespace EFCP.FinanceInvoice.Domain.Enums;

public enum InvoiceStatus
{
    Draft = 0,
    Submitted = 1,
    PendingApproval = 2,
    Approved = 3,
    Rejected = 4,
    ChangesRequested = 5,
    PaymentPending = 6,
    Paid = 7,
    Cancelled = 8
}
