using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Organization;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/departments")]
public sealed class DepartmentsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;
    private readonly IValidator<CreateDepartmentRequest> _createValidator;
    private readonly IValidator<UpdateDepartmentRequest> _updateValidator;

    public DepartmentsController(
        IOrganizationService organizationService,
        IValidator<CreateDepartmentRequest> createValidator,
        IValidator<UpdateDepartmentRequest> updateValidator)
    {
        _organizationService = organizationService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> List(CancellationToken cancellationToken) =>
        Ok(await _organizationService.GetDepartmentsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PermissionCodes.DepartmentsManage)]
    public async Task<ActionResult<DepartmentDto>> Create(
        [FromBody] CreateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _organizationService.CreateDepartmentAsync(request, HttpContext.TraceIdentifier, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.DepartmentsManage)]
    public async Task<ActionResult<DepartmentDto>> Update(
        Guid id,
        [FromBody] UpdateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _organizationService.UpdateDepartmentAsync(id, request, HttpContext.TraceIdentifier, cancellationToken));
    }
}
