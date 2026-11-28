using System.Text.Json;
using ClosedXML.Excel;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Features.Reports;
using EFCP.FinanceInvoice.Domain.Enums;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EFCP.FinanceInvoice.Infrastructure.Services;

public sealed class ReportService : IReportService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IDistributedCache _cache;

    static ReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public ReportService(
        FinanceDbContext db,
        ITenantContext tenantContext,
        IDistributedCache cache)
    {
        _db = db;
        _tenantContext = tenantContext;
        _cache = cache;
    }

    public async Task<FinancialSummaryReportDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var cacheKey = $"efcp:{tenantId:N}:report-summary";

        var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cached))
            return JsonSerializer.Deserialize<FinancialSummaryReportDto>(cached)!;

        var invoices = await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Vendor)
            .Include(i => i.ApprovalSteps)
                .ThenInclude(s => s.Actions)
            .ToListAsync(cancellationToken);

        var deptMap = await _db.DepartmentSnapshots
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var approvedStatuses = new[] { InvoiceStatus.Approved, InvoiceStatus.PaymentPending, InvoiceStatus.Paid };

        var turnaroundHours = invoices
            .Where(i => i.SubmittedAtUtc.HasValue && approvedStatuses.Contains(i.Status))
            .Select(i =>
            {
                var lastApproval = i.ApprovalSteps
                    .SelectMany(s => s.Actions)
                    .Where(a => a.Decision == ApprovalDecision.Approve)
                    .OrderByDescending(a => a.ActedAtUtc)
                    .FirstOrDefault();
                return lastApproval is null ? (double?)null : (lastApproval.ActedAtUtc - i.SubmittedAtUtc!.Value).TotalHours;
            })
            .Where(h => h.HasValue)
            .Select(h => (decimal)h!.Value)
            .ToList();

        var monthly = invoices
            .Where(i => approvedStatuses.Contains(i.Status))
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new MonthlySpendDto($"{g.Key.Year:D4}-{g.Key.Month:D2}", g.Sum(x => x.GrandTotal), g.Count()))
            .ToList();

        var byDept = invoices
            .Where(i => approvedStatuses.Contains(i.Status))
            .GroupBy(i => i.DepartmentId)
            .Select(g => new DepartmentSpendDto(
                g.Key,
                g.Key.HasValue && deptMap.TryGetValue(g.Key.Value, out var name) ? name : "Unassigned",
                g.Sum(x => x.GrandTotal),
                g.Count()))
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var byVendor = invoices
            .Where(i => approvedStatuses.Contains(i.Status))
            .GroupBy(i => new { i.VendorId, VendorName = i.Vendor?.LegalName ?? "Unknown" })
            .Select(g => new VendorSpendDto(g.Key.VendorId, g.Key.VendorName, g.Sum(x => x.GrandTotal), g.Count()))
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var summary = new FinancialSummaryReportDto(
            TotalInvoices: invoices.Count,
            DraftInvoices: invoices.Count(i => i.Status == InvoiceStatus.Draft),
            PendingInvoices: invoices.Count(i => i.Status is InvoiceStatus.Submitted or InvoiceStatus.PendingApproval),
            ApprovedInvoices: invoices.Count(i => i.Status is InvoiceStatus.Approved or InvoiceStatus.PaymentPending),
            RejectedInvoices: invoices.Count(i => i.Status == InvoiceStatus.Rejected),
            PaidInvoices: invoices.Count(i => i.Status == InvoiceStatus.Paid),
            TotalApprovedSpend: invoices.Where(i => approvedStatuses.Contains(i.Status)).Sum(i => i.GrandTotal),
            TotalPaidSpend: invoices.Where(i => i.Status == InvoiceStatus.Paid).Sum(i => i.GrandTotal),
            AverageApprovalTurnaroundHours: turnaroundHours.Count == 0 ? 0m : Math.Round(turnaroundHours.Average(), 2),
            MonthlySpending: monthly,
            DepartmentSpending: byDept,
            VendorSpending: byVendor);

        await _cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(summary),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30) },
            cancellationToken);

        return summary;
    }

    public async Task<IReadOnlyList<GstSummaryDto>> GetGstSummaryAsync(CancellationToken cancellationToken)
    {
        var taxes = await _db.InvoiceTaxes
            .AsNoTracking()
            .Where(t => t.Invoice!.Status != InvoiceStatus.Cancelled && t.Invoice.Status != InvoiceStatus.Rejected)
            .ToListAsync(cancellationToken);

        return taxes
            .GroupBy(t => new { t.TaxType, t.RatePercent })
            .OrderBy(g => g.Key.TaxType)
            .ThenBy(g => g.Key.RatePercent)
            .Select(g => new GstSummaryDto(
                g.Key.TaxType.ToString(),
                g.Key.RatePercent,
                g.Sum(x => x.TaxableAmount),
                g.Sum(x => x.TaxAmount)))
            .ToList();
    }

    public async Task<ExportFileResult> ExportAsync(string format, CancellationToken cancellationToken)
    {
        var summary = await GetSummaryAsync(cancellationToken);
        var gst = await GetGstSummaryAsync(cancellationToken);

        return format.Trim().ToLowerInvariant() switch
        {
            "xlsx" or "excel" => BuildExcel(summary, gst),
            "pdf" => BuildPdf(summary, gst),
            _ => throw new ArgumentException($"Unsupported export format '{format}'. Use 'xlsx' or 'pdf'.")
        };
    }

    private static ExportFileResult BuildExcel(FinancialSummaryReportDto summary, IReadOnlyList<GstSummaryDto> gst)
    {
        using var wb = new XLWorkbook();

        var overview = wb.Worksheets.Add("Summary");
        overview.Cell(1, 1).Value = "EFCP Financial Operations Report";
        overview.Cell(1, 1).Style.Font.Bold = true;
        overview.Cell(3, 1).Value = "Total Invoices"; overview.Cell(3, 2).Value = summary.TotalInvoices;
        overview.Cell(4, 1).Value = "Pending Invoices"; overview.Cell(4, 2).Value = summary.PendingInvoices;
        overview.Cell(5, 1).Value = "Approved Invoices"; overview.Cell(5, 2).Value = summary.ApprovedInvoices;
        overview.Cell(6, 1).Value = "Paid Invoices"; overview.Cell(6, 2).Value = summary.PaidInvoices;
        overview.Cell(7, 1).Value = "Total Approved Spend"; overview.Cell(7, 2).Value = summary.TotalApprovedSpend;
        overview.Cell(8, 1).Value = "Total Paid Spend"; overview.Cell(8, 2).Value = summary.TotalPaidSpend;
        overview.Columns().AdjustToContents();

        var gstSheet = wb.Worksheets.Add("GST Summary");
        gstSheet.Cell(1, 1).Value = "Tax Type";
        gstSheet.Cell(1, 2).Value = "Rate %";
        gstSheet.Cell(1, 3).Value = "Taxable Amount";
        gstSheet.Cell(1, 4).Value = "Tax Amount";
        for (var i = 0; i < gst.Count; i++)
        {
            var row = i + 2;
            gstSheet.Cell(row, 1).Value = gst[i].TaxType;
            gstSheet.Cell(row, 2).Value = gst[i].RatePercent;
            gstSheet.Cell(row, 3).Value = gst[i].TaxableAmount;
            gstSheet.Cell(row, 4).Value = gst[i].TaxAmount;
        }
        gstSheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return new ExportFileResult(
            ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"efcp-financial-report-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    private static ExportFileResult BuildPdf(FinancialSummaryReportDto summary, IReadOnlyList<GstSummaryDto> gst)
    {
        var bytes = QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.Header().Text("EFCP Financial & GST Summary Report").SemiBold().FontSize(18).FontColor(Colors.Indigo.Darken2);
                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Text($"Total Invoices: {summary.TotalInvoices} | Pending: {summary.PendingInvoices} | Approved: {summary.ApprovedInvoices} | Paid: {summary.PaidInvoices}");
                    col.Item().Text($"Total Approved Spend: INR {summary.TotalApprovedSpend:N2} | Paid Spend: INR {summary.TotalPaidSpend:N2}");
                    col.Item().Text($"Avg Approval Turnaround: {summary.AverageApprovalTurnaroundHours:N2} hrs");

                    col.Item().PaddingTop(10).Text("GST Breakdown").SemiBold().FontSize(13);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                        });
                        table.Header(h =>
                        {
                            h.Cell().Text("Tax Type").SemiBold();
                            h.Cell().Text("Rate %").SemiBold();
                            h.Cell().Text("Taxable").SemiBold();
                            h.Cell().Text("Tax").SemiBold();
                        });
                        foreach (var g in gst)
                        {
                            table.Cell().Text(g.TaxType);
                            table.Cell().Text($"{g.RatePercent:N2}%");
                            table.Cell().Text($"{g.TaxableAmount:N2}");
                            table.Cell().Text($"{g.TaxAmount:N2}");
                        }
                    });
                });
                page.Footer().AlignRight().Text($"Generated UTC {DateTime.UtcNow:yyyy-MM-dd HH:mm}");
            });
        }).GeneratePdf();

        return new ExportFileResult(bytes, "application/pdf", $"efcp-financial-report-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }
}
