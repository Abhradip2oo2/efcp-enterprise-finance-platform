namespace EFCP.FinanceInvoice.Domain.Enums;

public enum ApprovalStepStatus
{
    Pending = 0,
    Active = 1,
    Approved = 2,
    Rejected = 3,
    ChangesRequested = 4,
    Skipped = 5,
    Cancelled = 6
}
