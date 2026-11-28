using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Reports;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("summary")]
    [RequirePermission(PermissionCodes.ReportsRead)]
    public async Task<ActionResult<FinancialSummaryReportDto>> Summary(CancellationToken cancellationToken) =>
        Ok(await _reportService.GetSummaryAsync(cancellationToken));

    [HttpGet("gst")]
    [RequirePermission(PermissionCodes.ReportsRead)]
    public async Task<ActionResult<IReadOnlyList<GstSummaryDto>>> Gst(CancellationToken cancellationToken) =>
        Ok(await _reportService.GetGstSummaryAsync(cancellationToken));

    [HttpGet("export")]
    [RequirePermission(PermissionCodes.ReportsExport)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", CancellationToken cancellationToken = default)
    {
        var file = await _reportService.ExportAsync(format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
