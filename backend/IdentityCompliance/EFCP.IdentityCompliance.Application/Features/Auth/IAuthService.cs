namespace EFCP.IdentityCompliance.Application.Features.Auth;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterOrganizationAsync(
        RegisterOrganizationRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken);

    Task<AuthResponseDto> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken);

    Task<AuthResponseDto> RefreshAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken);

    Task LogoutAsync(
        LogoutRequest request,
        string correlationId,
        CancellationToken cancellationToken);
}
