using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/approval-workflows")]
public sealed class ApprovalWorkflowsController : ControllerBase
{
    private readonly IApprovalService _approvalService;
    private readonly IValidator<SaveApprovalWorkflowRequest> _validator;

    public ApprovalWorkflowsController(
        IApprovalService approvalService,
        IValidator<SaveApprovalWorkflowRequest> validator)
    {
        _approvalService = approvalService;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.InvoicesRead)]
    public async Task<ActionResult<IReadOnlyList<ApprovalWorkflowDto>>> List(CancellationToken cancellationToken) =>
        Ok(await _approvalService.GetWorkflowsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PermissionCodes.TenantSettingsManage)]
    public async Task<ActionResult<ApprovalWorkflowDto>> Create(
        [FromBody] SaveApprovalWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _approvalService.CreateWorkflowAsync(request, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.TenantSettingsManage)]
    public async Task<ActionResult<ApprovalWorkflowDto>> Update(
        Guid id,
        [FromBody] SaveApprovalWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _approvalService.UpdateWorkflowAsync(id, request, cancellationToken));
    }
}
