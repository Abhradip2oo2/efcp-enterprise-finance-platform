namespace EFCP.FinanceInvoice.Application.Features.Reports;

public sealed record MonthlySpendDto(string Month, decimal TotalAmount, int InvoiceCount);
public sealed record DepartmentSpendDto(Guid? DepartmentId, string DepartmentName, decimal TotalAmount, int InvoiceCount);
public sealed record VendorSpendDto(Guid VendorId, string VendorName, decimal TotalAmount, int InvoiceCount);
public sealed record GstSummaryDto(string TaxType, decimal RatePercent, decimal TaxableAmount, decimal TaxAmount);

public sealed record FinancialSummaryReportDto(
    int TotalInvoices,
    int DraftInvoices,
    int PendingInvoices,
    int ApprovedInvoices,
    int RejectedInvoices,
    int PaidInvoices,
    decimal TotalApprovedSpend,
    decimal TotalPaidSpend,
    decimal AverageApprovalTurnaroundHours,
    IReadOnlyList<MonthlySpendDto> MonthlySpending,
    IReadOnlyList<DepartmentSpendDto> DepartmentSpending,
    IReadOnlyList<VendorSpendDto> VendorSpending);

public sealed record ExportFileResult(byte[] Content, string ContentType, string FileName);

public interface IReportService
{
    Task<FinancialSummaryReportDto> GetSummaryAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<GstSummaryDto>> GetGstSummaryAsync(CancellationToken cancellationToken);
    Task<ExportFileResult> ExportAsync(string format, CancellationToken cancellationToken);
}
