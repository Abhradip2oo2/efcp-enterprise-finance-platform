using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Payments;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet("payments")]
    [RequirePermission(PermissionCodes.InvoicesRead)]
    public async Task<ActionResult<PagedResult<PaymentDto>>> List(
        [FromQuery] Guid? invoiceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _paymentService.GetPaymentsAsync(invoiceId, page, pageSize, cancellationToken));

    [HttpPost("invoices/{invoiceId:guid}/payments")]
    [RequirePermission(PermissionCodes.PaymentsRecord)]
    public async Task<ActionResult<PaymentDto>> Record(
        Guid invoiceId,
        [FromBody] RecordPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await _paymentService.RecordPaymentAsync(invoiceId, request, HttpContext.TraceIdentifier, cancellationToken);
        return CreatedAtAction(nameof(List), new { invoiceId = payment.InvoiceId }, payment);
    }
}
