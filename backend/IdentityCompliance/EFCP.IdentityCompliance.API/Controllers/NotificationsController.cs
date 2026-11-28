using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly IComplianceService _complianceService;

    public NotificationsController(IComplianceService complianceService)
    {
        _complianceService = complianceService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> List(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _complianceService.GetMyNotificationsAsync(unreadOnly, page, pageSize, cancellationToken));

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await _complianceService.MarkNotificationAsReadAsync(id, cancellationToken);
        return NoContent();
    }
}
