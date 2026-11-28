using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Organization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1")]
[RequirePermission(PermissionCodes.RolesManage)]
public sealed class RolesController : ControllerBase
{
    private readonly IOrganizationService _organizationService;

    public RolesController(IOrganizationService organizationService)
    {
        _organizationService = organizationService;
    }

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(CancellationToken cancellationToken) =>
        Ok(await _organizationService.GetRolesAsync(cancellationToken));

    [HttpGet("permissions")]
    public async Task<ActionResult<IReadOnlyList<PermissionDto>>> GetPermissions(CancellationToken cancellationToken) =>
        Ok(await _organizationService.GetPermissionsAsync(cancellationToken));
}
