namespace EFCP.FinanceInvoice.Domain.Enums;

public enum PaymentMethod
{
    BankTransfer = 0,
    NEFT = 1,
    RTGS = 2,
    UPI = 3,
    Cheque = 4
}

public enum PaymentStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Reversed = 3
}
