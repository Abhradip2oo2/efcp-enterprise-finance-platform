using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Organization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/tenants")]
public sealed class TenantsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;
    private readonly IValidator<UpdateTenantSettingsRequest> _updateValidator;

    public TenantsController(
        IOrganizationService organizationService,
        IValidator<UpdateTenantSettingsRequest> updateValidator)
    {
        _organizationService = organizationService;
        _updateValidator = updateValidator;
    }

    [HttpGet("current")]
    [RequirePermission(PermissionCodes.TenantSettingsManage)]
    public async Task<ActionResult<TenantSettingsDto>> GetCurrent(CancellationToken cancellationToken) =>
        Ok(await _organizationService.GetCurrentTenantAsync(cancellationToken));

    [HttpPut("current/settings")]
    [RequirePermission(PermissionCodes.TenantSettingsManage)]
    public async Task<ActionResult<TenantSettingsDto>> UpdateSettings(
        [FromBody] UpdateTenantSettingsRequest request,
        CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _organizationService.UpdateTenantSettingsAsync(request, HttpContext.TraceIdentifier, cancellationToken));
    }
}
