namespace EFCP.IdentityCompliance.Application.Features.Auth;

public sealed record RegisterOrganizationRequest(
    string OrganizationName,
    string Slug,
    string GstStateCode,
    string AdminFullName,
    string AdminEmail,
    string Password,
    string Currency = "INR",
    int FiscalYearStartMonth = 4);

public sealed record LoginRequest(
    string TenantSlug,
    string Email,
    string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthenticatedUserDto(
    Guid UserId,
    Guid TenantId,
    string TenantSlug,
    string Email,
    string FullName,
    Guid? DepartmentId,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public sealed record AuthResponseDto(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUserDto User);
