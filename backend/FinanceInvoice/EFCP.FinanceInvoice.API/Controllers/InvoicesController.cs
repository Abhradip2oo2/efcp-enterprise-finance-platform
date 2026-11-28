using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/invoices")]
public sealed class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly IApprovalService _approvalService;
    private readonly IValidator<CreateInvoiceRequest> _createValidator;
    private readonly IValidator<UpdateInvoiceRequest> _updateValidator;

    public InvoicesController(
        IInvoiceService invoiceService,
        IApprovalService approvalService,
        IValidator<CreateInvoiceRequest> createValidator,
        IValidator<UpdateInvoiceRequest> updateValidator)
    {
        _invoiceService = invoiceService;
        _approvalService = approvalService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.InvoicesRead)]
    public async Task<ActionResult<PagedResult<InvoiceSummaryDto>>> Search(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? vendorId,
        [FromQuery] Guid? departmentId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new InvoiceSearchQuery(search, status, vendorId, departmentId, fromDate, toDate, page, pageSize);
        return Ok(await _invoiceService.SearchAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(PermissionCodes.InvoicesRead)]
    public async Task<ActionResult<InvoiceDetailDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _invoiceService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [RequirePermission(PermissionCodes.InvoicesCreate)]
    public async Task<ActionResult<InvoiceDetailDto>> CreateDraft(
        [FromBody] CreateInvoiceRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _invoiceService.CreateDraftAsync(request, idempotencyKey, cancellationToken);
        if (result.Replayed)
            Response.Headers["X-Idempotency-Replayed"] = "true";

        return CreatedAtAction(nameof(GetById), new { id = result.Invoice.Id }, result.Invoice);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.InvoicesCreate)]
    public async Task<ActionResult<InvoiceDetailDto>> UpdateDraft(
        Guid id,
        [FromBody] UpdateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _invoiceService.UpdateDraftAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/submit")]
    [RequirePermission(PermissionCodes.InvoicesSubmit)]
    public async Task<ActionResult<IReadOnlyList<ApprovalStepDto>>> Submit(Guid id, CancellationToken cancellationToken) =>
        Ok(await _approvalService.SubmitInvoiceAsync(id, HttpContext.TraceIdentifier, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(PermissionCodes.InvoicesCreate)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await _invoiceService.CancelAsync(id, HttpContext.TraceIdentifier, cancellationToken);
        return NoContent();
    }
}
