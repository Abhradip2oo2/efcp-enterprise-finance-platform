using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Domain.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/approvals")]
public sealed class ApprovalsController : ControllerBase
{
    private readonly IApprovalService _approvalService;
    private readonly IValidator<DelegateApprovalRequest> _delegateValidator;

    public ApprovalsController(
        IApprovalService approvalService,
        IValidator<DelegateApprovalRequest> delegateValidator)
    {
        _approvalService = approvalService;
        _delegateValidator = delegateValidator;
    }

    [HttpGet("inbox")]
    [RequirePermission(PermissionCodes.InvoicesApprove)]
    public async Task<ActionResult<PagedResult<ApprovalStepDto>>> Inbox(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _approvalService.GetInboxAsync(page, pageSize, cancellationToken));

    [HttpGet("history")]
    [RequirePermission(PermissionCodes.InvoicesRead)]
    public async Task<ActionResult<PagedResult<ApprovalHistoryItemDto>>> History(
        [FromQuery] Guid? invoiceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await _approvalService.GetHistoryAsync(invoiceId, page, pageSize, cancellationToken));

    [HttpPost("steps/{stepId:guid}/approve")]
    [RequirePermission(PermissionCodes.InvoicesApprove)]
    public async Task<IActionResult> Approve(
        Guid stepId,
        [FromBody] ApprovalActionRequest? request,
        CancellationToken cancellationToken)
    {
        await _approvalService.ActOnStepAsync(stepId, ApprovalDecision.Approve, request?.Comment, HttpContext.TraceIdentifier, cancellationToken);
        return NoContent();
    }

    [HttpPost("steps/{stepId:guid}/reject")]
    [RequirePermission(PermissionCodes.InvoicesApprove)]
    public async Task<IActionResult> Reject(
        Guid stepId,
        [FromBody] ApprovalActionRequest request,
        CancellationToken cancellationToken)
    {
        await _approvalService.ActOnStepAsync(stepId, ApprovalDecision.Reject, request.Comment, HttpContext.TraceIdentifier, cancellationToken);
        return NoContent();
    }

    [HttpPost("steps/{stepId:guid}/request-changes")]
    [RequirePermission(PermissionCodes.InvoicesApprove)]
    public async Task<IActionResult> RequestChanges(
        Guid stepId,
        [FromBody] ApprovalActionRequest request,
        CancellationToken cancellationToken)
    {
        await _approvalService.ActOnStepAsync(stepId, ApprovalDecision.RequestChanges, request.Comment, HttpContext.TraceIdentifier, cancellationToken);
        return NoContent();
    }

    [HttpPost("steps/{stepId:guid}/delegate")]
    [RequirePermission(PermissionCodes.InvoicesApprove)]
    public async Task<IActionResult> Delegate(
        Guid stepId,
        [FromBody] DelegateApprovalRequest request,
        CancellationToken cancellationToken)
    {
        await _delegateValidator.ValidateAndThrowAsync(request, cancellationToken);
        await _approvalService.DelegateStepAsync(stepId, request, cancellationToken);
        return NoContent();
    }
}
