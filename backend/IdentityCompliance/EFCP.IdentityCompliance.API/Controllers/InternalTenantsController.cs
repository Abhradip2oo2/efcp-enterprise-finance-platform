using EFCP.Contracts.Events.Identity;
using EFCP.IdentityCompliance.Application.Features.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[Route("api/v1/internal/tenants")]
[AllowAnonymous]
public sealed class InternalTenantsController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IConfiguration _configuration;

    public InternalTenantsController(
        ISubscriptionService subscriptionService,
        IConfiguration configuration)
    {
        _subscriptionService = subscriptionService;
        _configuration = configuration;
    }

    [HttpGet("{tenantId:guid}/entitlements")]
    public async Task<ActionResult<TenantEntitlementDto>> GetEntitlements(
        Guid tenantId,
        [FromHeader(Name = "X-Internal-Api-Key")] string? apiKey,
        CancellationToken cancellationToken)
    {
        var expectedKey = _configuration["InternalAuth:ApiKey"];
        if (string.IsNullOrWhiteSpace(expectedKey) || !string.Equals(expectedKey, apiKey, StringComparison.Ordinal))
            return Unauthorized();

        var result = await _subscriptionService.GetEntitlementsForTenantAsync(tenantId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }
}
