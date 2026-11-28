using EFCP.IdentityCompliance.Application.Common.Interfaces;
using Serilog.Context;

namespace EFCP.IdentityCompliance.API.Middleware;

/// <summary>
/// Resolves TenantContext exclusively from validated JWT claims after authentication runs.
/// Never trusts tenant headers or request body values for authenticated calls.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantClaim = context.User.FindFirst("tenant_id")?.Value;
            if (!Guid.TryParse(tenantClaim, out var tenantId) || tenantId == Guid.Empty)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Invalid tenant claim",
                    status = StatusCodes.Status401Unauthorized
                });
                return;
            }

            tenantContext.SetTenant(tenantId);

            using (LogContext.PushProperty("TenantId", tenantId))
            {
                await _next(context);
                return;
            }
        }

        await _next(context);
    }
}
