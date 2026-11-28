using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

/// <summary>
/// Read-only append-only audit trail API. Update and Delete endpoints are intentionally omitted.
/// </summary>
[ApiController]
[Route("api/v1/audit-logs")]
[RequirePermission(PermissionCodes.AuditRead)]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IComplianceService _complianceService;

    public AuditLogsController(IComplianceService complianceService)
    {
        _complianceService = complianceService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> Search(
        [FromQuery] string? entityType,
        [FromQuery] string? action,
        [FromQuery] Guid? actorUserId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var query = new AuditLogQuery(entityType, action, actorUserId, fromUtc, toUtc, page, pageSize);
        return Ok(await _complianceService.SearchAuditLogsAsync(query, cancellationToken));
    }
}
