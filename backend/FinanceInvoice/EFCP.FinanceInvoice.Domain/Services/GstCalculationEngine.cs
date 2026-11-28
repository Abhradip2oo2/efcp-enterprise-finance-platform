using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Services;

public sealed record GstLineInput(
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal GstRatePercent);

public sealed record GstLineResult(
    decimal TaxableAmount,
    decimal TaxAmount,
    decimal CgstAmount,
    decimal SgstAmount,
    decimal IgstAmount);

public sealed record GstTaxSummaryLine(
    GstTaxType TaxType,
    decimal RatePercent,
    decimal TaxableAmount,
    decimal TaxAmount);

public sealed record GstInvoiceResult(
    bool IsInterState,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    IReadOnlyList<GstLineResult> LineResults,
    IReadOnlyList<GstTaxSummaryLine> TaxSummaries);

/// <summary>
/// Configurable deterministic GST calculation engine (learning/simulation implementation, not a certified GSTN product).
/// Uses decimal arithmetic with MidpointRounding.AwayFromZero and guarantees CGST + SGST == TotalLineTax.
/// </summary>
public static class GstCalculationEngine
{
    private static readonly decimal[] DefaultAllowedSlabs = [0m, 5m, 12m, 18m, 28m];

    public static GstInvoiceResult Calculate(
        string supplierStateCode,
        string buyerStateCode,
        IReadOnlyList<GstLineInput> lines,
        IReadOnlyCollection<decimal>? allowedSlabs = null)
    {
        if (string.IsNullOrWhiteSpace(supplierStateCode) || supplierStateCode.Trim().Length != 2)
            throw new DomainException("gst.invalid_supplier_state", "Supplier GST state code must be 2 characters.");
        if (string.IsNullOrWhiteSpace(buyerStateCode) || buyerStateCode.Trim().Length != 2)
            throw new DomainException("gst.invalid_buyer_state", "Buyer GST state code must be 2 characters.");
        if (lines.Count == 0)
            throw new DomainException("gst.empty_lines", "At least one invoice line item is required.");

        var validSlabs = allowedSlabs ?? DefaultAllowedSlabs;
        var isInterState = !string.Equals(
            supplierStateCode.Trim(),
            buyerStateCode.Trim(),
            StringComparison.OrdinalIgnoreCase);

        var lineResults = new List<GstLineResult>(lines.Count);
        var summaryBuckets = new Dictionary<(GstTaxType Type, decimal Rate), (decimal Taxable, decimal Tax)>();

        decimal subTotal = 0m;
        decimal totalTax = 0m;

        foreach (var line in lines)
        {
            if (line.Quantity <= 0m)
                throw new DomainException("gst.invalid_quantity", "Line quantity must be greater than zero.");
            if (line.UnitPrice < 0m)
                throw new DomainException("gst.invalid_unit_price", "Line unit price cannot be negative.");
            if (line.DiscountAmount < 0m)
                throw new DomainException("gst.invalid_discount", "Discount cannot be negative.");
            if (!validSlabs.Contains(line.GstRatePercent))
                throw new DomainException("gst.unsupported_rate", $"GST rate {line.GstRatePercent}% is not in configured tax slabs.");

            var gross = Math.Round(line.Quantity * line.UnitPrice, 2, MidpointRounding.AwayFromZero);
            if (line.DiscountAmount > gross)
                throw new DomainException("gst.discount_exceeds_gross", "Discount cannot exceed line gross amount.");

            var taxable = gross - Math.Round(line.DiscountAmount, 2, MidpointRounding.AwayFromZero);
            var lineTax = Math.Round(taxable * (line.GstRatePercent / 100m), 2, MidpointRounding.AwayFromZero);

            decimal cgst = 0m, sgst = 0m, igst = 0m;
            if (isInterState)
            {
                igst = lineTax;
                Accumulate(summaryBuckets, GstTaxType.IGST, line.GstRatePercent, taxable, igst);
            }
            else
            {
                var halfRate = line.GstRatePercent / 2m;
                cgst = Math.Round(lineTax / 2m, 2, MidpointRounding.AwayFromZero);
                sgst = lineTax - cgst;
                Accumulate(summaryBuckets, GstTaxType.CGST, halfRate, taxable, cgst);
                Accumulate(summaryBuckets, GstTaxType.SGST, halfRate, taxable, sgst);
            }

            subTotal += taxable;
            totalTax += lineTax;
            lineResults.Add(new GstLineResult(taxable, lineTax, cgst, sgst, igst));
        }

        var taxSummaries = summaryBuckets
            .OrderBy(kv => kv.Key.Type)
            .ThenBy(kv => kv.Key.Rate)
            .Select(kv => new GstTaxSummaryLine(kv.Key.Type, kv.Key.Rate, kv.Value.Taxable, kv.Value.Tax))
            .ToList();

        return new GstInvoiceResult(
            isInterState,
            subTotal,
            totalTax,
            subTotal + totalTax,
            lineResults,
            taxSummaries);
    }

    private static void Accumulate(
        IDictionary<(GstTaxType Type, decimal Rate), (decimal Taxable, decimal Tax)> buckets,
        GstTaxType type,
        decimal rate,
        decimal taxable,
        decimal tax)
    {
        var key = (type, rate);
        if (buckets.TryGetValue(key, out var existing))
            buckets[key] = (existing.Taxable + taxable, existing.Tax + tax);
        else
            buckets[key] = (taxable, tax);
    }
}
