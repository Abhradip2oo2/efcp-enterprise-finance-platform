using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;
using EFCP.FinanceInvoice.Domain.Services;

namespace EFCP.FinanceInvoice.Domain.Entities;

public sealed record InvoiceItemSpec(
    string Description,
    string? HsnSacCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal GstRatePercent);

public class Invoice : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid VendorId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public DateOnly InvoiceDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public decimal SubTotal { get; private set; }
    public decimal TotalTax { get; private set; }
    public decimal GrandTotal { get; private set; }
    public string Currency { get; private set; } = "INR";
    public string? Notes { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Vendor? Vendor { get; private set; }
    public ICollection<InvoiceItem> Items { get; private set; } = new List<InvoiceItem>();
    public ICollection<InvoiceTax> Taxes { get; private set; } = new List<InvoiceTax>();
    public ICollection<ApprovalStep> ApprovalSteps { get; private set; } = new List<ApprovalStep>();
    public ICollection<Payment> Payments { get; private set; } = new List<Payment>();
    public ICollection<Document> Documents { get; private set; } = new List<Document>();

    private Invoice() { }

    public Invoice(
        Guid tenantId,
        Guid vendorId,
        Guid? departmentId,
        Guid createdByUserId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        string currency = "INR",
        string? notes = null)
    {
        if (tenantId == Guid.Empty || vendorId == Guid.Empty || createdByUserId == Guid.Empty)
            throw new DomainException("invoice.invalid_refs", "TenantId, VendorId, and CreatedByUserId are required.");
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new DomainException("invoice.invalid_number", "Invoice number is required.");
        if (dueDate < invoiceDate)
            throw new DomainException("invoice.invalid_dates", "Due date cannot precede invoice date.");

        TenantId = tenantId;
        VendorId = vendorId;
        DepartmentId = departmentId;
        CreatedByUserId = createdByUserId;
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        Notes = notes?.Trim();
        Status = InvoiceStatus.Draft;
    }

    public void UpdateDraftDetails(
        Guid? departmentId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        string? notes)
    {
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.ChangesRequested))
            throw new DomainException("invoice.not_editable", $"Cannot edit invoice while in '{Status}' status.");
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new DomainException("invoice.invalid_number", "Invoice number is required.");
        if (dueDate < invoiceDate)
            throw new DomainException("invoice.invalid_dates", "Due date cannot precede invoice date.");

        DepartmentId = departmentId;
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        Notes = notes?.Trim();
        Status = InvoiceStatus.Draft;
    }

    public void RecalculateAndReplaceItems(
        string vendorStateCode,
        string buyerStateCode,
        IReadOnlyList<InvoiceItemSpec> itemSpecs)
    {
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.ChangesRequested))
            throw new DomainException("invoice.not_editable", $"Cannot modify line items while in '{Status}' status.");

        var gstInputs = itemSpecs
            .Select(s => new GstLineInput(s.Quantity, s.UnitPrice, s.DiscountAmount, s.GstRatePercent))
            .ToList();

        var result = GstCalculationEngine.Calculate(vendorStateCode, buyerStateCode, gstInputs);

        Items.Clear();
        Taxes.Clear();

        for (var i = 0; i < itemSpecs.Count; i++)
        {
            var spec = itemSpecs[i];
            var calc = result.LineResults[i];
            Items.Add(new InvoiceItem(
                TenantId,
                Id,
                spec.Description,
                spec.HsnSacCode,
                spec.Quantity,
                spec.UnitPrice,
                spec.DiscountAmount,
                spec.GstRatePercent,
                calc.TaxableAmount,
                calc.TaxAmount));
        }

        foreach (var taxSummary in result.TaxSummaries)
        {
            Taxes.Add(new InvoiceTax(
                TenantId,
                Id,
                taxSummary.TaxType,
                taxSummary.RatePercent,
                taxSummary.TaxableAmount,
                taxSummary.TaxAmount));
        }

        SubTotal = result.SubTotal;
        TotalTax = result.TotalTax;
        GrandTotal = result.GrandTotal;
    }

    public void Submit(Guid submittedByUserId, DateTime utcNow)
    {
        if (Status != InvoiceStatus.Draft)
            throw new DomainException("invoice.invalid_transition", $"Cannot submit invoice from '{Status}' status.");
        if (Items.Count == 0 || GrandTotal <= 0m)
            throw new DomainException("invoice.empty_items", "Invoice must contain valid line items with positive total before submission.");

        SubmittedByUserId = submittedByUserId;
        SubmittedAtUtc = utcNow;
        Status = InvoiceStatus.Submitted;
    }

    public void MoveToPendingApproval()
    {
        if (Status != InvoiceStatus.Submitted)
            throw new DomainException("invoice.invalid_transition", $"Cannot move to PendingApproval from '{Status}'.");
        Status = InvoiceStatus.PendingApproval;
    }

    public void MarkApproved()
    {
        if (Status is not (InvoiceStatus.Submitted or InvoiceStatus.PendingApproval))
            throw new DomainException("invoice.invalid_transition", $"Cannot approve invoice from '{Status}'.");
        Status = InvoiceStatus.Approved;
    }

    public void MarkRejected(string reason)
    {
        if (Status != InvoiceStatus.PendingApproval)
            throw new DomainException("invoice.invalid_transition", $"Cannot reject invoice from '{Status}'.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("invoice.rejection_reason_required", "Rejection reason is required.");

        RejectionReason = reason.Trim();
        Status = InvoiceStatus.Rejected;
    }

    public void RequestChanges(string reason)
    {
        if (Status != InvoiceStatus.PendingApproval)
            throw new DomainException("invoice.invalid_transition", $"Cannot request changes from '{Status}'.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("invoice.changes_reason_required", "Comment is required when requesting changes.");

        RejectionReason = reason.Trim();
        Status = InvoiceStatus.ChangesRequested;
    }

    public void MarkPaymentPending()
    {
        if (Status != InvoiceStatus.Approved)
            throw new DomainException("invoice.invalid_transition", $"Cannot mark PaymentPending from '{Status}'.");
        Status = InvoiceStatus.PaymentPending;
    }

    public void MarkPaid()
    {
        if (Status is not (InvoiceStatus.Approved or InvoiceStatus.PaymentPending))
            throw new DomainException("invoice.invalid_transition", $"Cannot mark Paid from '{Status}'.");
        Status = InvoiceStatus.Paid;
    }

    public void Cancel()
    {
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.ChangesRequested))
            throw new DomainException("invoice.invalid_transition", $"Only Draft or ChangesRequested invoices can be cancelled (current: '{Status}').");
        Status = InvoiceStatus.Cancelled;
    }
}
