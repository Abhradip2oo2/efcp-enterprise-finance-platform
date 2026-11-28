using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class InvoiceItem : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string? HsnSacCode { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal GstRatePercent { get; private set; }
    public decimal TaxableAmount { get; private set; }
    public decimal TaxAmount { get; private set; }

    public Invoice? Invoice { get; private set; }

    private InvoiceItem() { }

    public InvoiceItem(
        Guid tenantId,
        Guid invoiceId,
        string description,
        string? hsnSacCode,
        decimal quantity,
        decimal unitPrice,
        decimal discountAmount,
        decimal gstRatePercent,
        decimal taxableAmount,
        decimal taxAmount)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("invoice_item.invalid_description", "Item description is required.");

        TenantId = tenantId;
        InvoiceId = invoiceId;
        Description = description.Trim();
        HsnSacCode = hsnSacCode?.Trim().ToUpperInvariant();
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountAmount = discountAmount;
        GstRatePercent = gstRatePercent;
        TaxableAmount = taxableAmount;
        TaxAmount = taxAmount;
    }
}
