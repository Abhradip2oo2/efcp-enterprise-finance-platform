using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class Payment : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; } = PaymentStatus.Completed;
    public DateTime PaidAtUtc { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Invoice? Invoice { get; private set; }

    private Payment() { }

    public Payment(
        Guid tenantId,
        Guid invoiceId,
        decimal amount,
        PaymentMethod paymentMethod,
        string paymentReference,
        DateTime paidAtUtc,
        Guid recordedByUserId)
    {
        if (amount <= 0m)
            throw new DomainException("payment.invalid_amount", "Payment amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(paymentReference))
            throw new DomainException("payment.invalid_reference", "Payment reference is required.");

        TenantId = tenantId;
        InvoiceId = invoiceId;
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        PaymentMethod = paymentMethod;
        PaymentReference = paymentReference.Trim();
        PaidAtUtc = paidAtUtc;
        RecordedByUserId = recordedByUserId;
        Status = PaymentStatus.Completed;
    }
}
