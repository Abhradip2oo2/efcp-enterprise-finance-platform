using EFCP.IdentityCompliance.API.Security;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Application.Features.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/subscriptions")]
public sealed class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;

    public SubscriptionsController(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.GetPlansAsync(cancellationToken));

    [HttpGet("current")]
    [Authorize]
    public async Task<ActionResult<TenantSubscriptionDto>> GetCurrent(CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.GetCurrentAsync(cancellationToken));

    [HttpPut("current")]
    [RequirePermission(PermissionCodes.SubscriptionsManage)]
    public async Task<ActionResult<TenantSubscriptionDto>> ChangePlan(
        [FromBody] ChangeSubscriptionPlanRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.ChangePlanAsync(request, HttpContext.TraceIdentifier, cancellationToken));
}
