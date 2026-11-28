using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Organization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[RequirePermission(PermissionCodes.UsersManage)]
public sealed class UsersController : ControllerBase
{
    private readonly IOrganizationService _organizationService;
    private readonly IValidator<CreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRequest> _updateValidator;
    private readonly IValidator<AssignUserRolesRequest> _rolesValidator;

    public UsersController(
        IOrganizationService organizationService,
        IValidator<CreateUserRequest> createValidator,
        IValidator<UpdateUserRequest> updateValidator,
        IValidator<AssignUserRolesRequest> rolesValidator)
    {
        _organizationService = organizationService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _rolesValidator = rolesValidator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> List(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _organizationService.GetUsersAsync(search, departmentId, isActive, page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _organizationService.GetUserByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _organizationService.CreateUserAsync(request, HttpContext.TraceIdentifier, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _organizationService.UpdateUserAsync(id, request, HttpContext.TraceIdentifier, cancellationToken));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _organizationService.ChangeUserStatusAsync(id, request.IsActive, HttpContext.TraceIdentifier, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/roles")]
    [RequirePermission(PermissionCodes.RolesManage)]
    public async Task<ActionResult<UserDto>> AssignRoles(
        Guid id,
        [FromBody] AssignUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        await _rolesValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _organizationService.AssignUserRolesAsync(id, request, HttpContext.TraceIdentifier, cancellationToken));
    }
}
