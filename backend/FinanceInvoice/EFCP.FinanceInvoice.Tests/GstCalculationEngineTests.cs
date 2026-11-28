using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;
using EFCP.FinanceInvoice.Domain.Services;
using FluentAssertions;

namespace EFCP.FinanceInvoice.Tests;

public class GstCalculationEngineTests
{
    [Fact]
    public void IntraState_Invoice_Should_Split_Into_Equal_Cgst_And_Sgst()
    {
        var result = GstCalculationEngine.Calculate(
            supplierStateCode: "27",
            buyerStateCode: "27",
            [
                new GstLineInput(Quantity: 2m, UnitPrice: 1000m, DiscountAmount: 0m, GstRatePercent: 18m)
            ]);

        result.IsInterState.Should().BeFalse();
        result.SubTotal.Should().Be(2000.00m);
        result.TotalTax.Should().Be(360.00m);
        result.GrandTotal.Should().Be(2360.00m);

        result.TaxSummaries.Should().HaveCount(2);
        result.TaxSummaries.Should().Contain(t => t.TaxType == GstTaxType.CGST && t.RatePercent == 9m && t.TaxAmount == 180.00m);
        result.TaxSummaries.Should().Contain(t => t.TaxType == GstTaxType.SGST && t.RatePercent == 9m && t.TaxAmount == 180.00m);
    }

    [Fact]
    public void IntraState_OddPaise_Tax_Should_Preserve_Cgst_Plus_Sgst_Equals_TotalTax()
    {
        // 100.10 * 5% = 5.005 -> rounds AwayFromZero to 5.01
        // CGST = 2.51, SGST = 2.50 -> sum is exact 5.01 (no 1-paise drift)
        var result = GstCalculationEngine.Calculate(
            "27",
            "27",
            [new GstLineInput(1m, 100.10m, 0m, 5m)]);

        result.TotalTax.Should().Be(5.01m);
        var line = result.LineResults.Single();
        (line.CgstAmount + line.SgstAmount).Should().Be(line.TaxAmount);
        line.CgstAmount.Should().Be(2.51m);
        line.SgstAmount.Should().Be(2.50m);
    }

    [Fact]
    public void InterState_Invoice_Should_Compute_Igst_With_Discounts()
    {
        var result = GstCalculationEngine.Calculate(
            supplierStateCode: "27",
            buyerStateCode: "29",
            [
                new GstLineInput(Quantity: 10m, UnitPrice: 500m, DiscountAmount: 500m, GstRatePercent: 18m)
            ]);

        result.IsInterState.Should().BeTrue();
        result.SubTotal.Should().Be(4500.00m);
        result.TotalTax.Should().Be(810.00m);
        result.GrandTotal.Should().Be(5310.00m);
        result.TaxSummaries.Should().ContainSingle(t => t.TaxType == GstTaxType.IGST && t.RatePercent == 18m && t.TaxAmount == 810.00m);
    }

    [Fact]
    public void Unsupported_Gst_Slab_Should_Throw_DomainException()
    {
        var act = () => GstCalculationEngine.Calculate(
            "27",
            "27",
            [new GstLineInput(1m, 100m, 0m, 15m)]);

        act.Should().Throw<DomainException>().Which.Code.Should().Be("gst.unsupported_rate");
    }
}
