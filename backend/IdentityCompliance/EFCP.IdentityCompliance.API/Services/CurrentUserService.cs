using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EFCP.IdentityCompliance.Application.Common.Interfaces;

namespace EFCP.IdentityCompliance.API.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => ParseGuidClaim(JwtRegisteredClaimNames.Sub) ?? ParseGuidClaim(ClaimTypes.NameIdentifier);

    public Guid? TenantId => ParseGuidClaim("tenant_id");

    public Guid? DepartmentId => ParseGuidClaim("department_id");

    public string? Email => Principal?.FindFirstValue(JwtRegisteredClaimNames.Email) ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct(StringComparer.Ordinal).ToArray() ?? [];

    public IReadOnlyCollection<string> Permissions =>
        Principal?.FindAll("perm").Select(c => c.Value).Distinct(StringComparer.Ordinal).ToArray() ?? [];

    private Guid? ParseGuidClaim(string claimType)
    {
        var raw = Principal?.FindFirstValue(claimType);
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
