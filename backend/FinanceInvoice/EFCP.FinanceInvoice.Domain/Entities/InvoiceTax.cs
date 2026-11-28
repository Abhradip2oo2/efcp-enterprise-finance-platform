using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class InvoiceTax : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public GstTaxType TaxType { get; private set; }
    public decimal RatePercent { get; private set; }
    public decimal TaxableAmount { get; private set; }
    public decimal TaxAmount { get; private set; }

    public Invoice? Invoice { get; private set; }

    private InvoiceTax() { }

    public InvoiceTax(
        Guid tenantId,
        Guid invoiceId,
        GstTaxType taxType,
        decimal ratePercent,
        decimal taxableAmount,
        decimal taxAmount)
    {
        TenantId = tenantId;
        InvoiceId = invoiceId;
        TaxType = taxType;
        RatePercent = ratePercent;
        TaxableAmount = taxableAmount;
        TaxAmount = taxAmount;
    }
}
