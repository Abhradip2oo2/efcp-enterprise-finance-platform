namespace EFCP.IdentityCompliance.Application.Common.Interfaces;

public sealed record TokenPairResult(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    string RefreshTokenHash,
    DateTime RefreshTokenExpiresAtUtc);

public sealed record JwkPublicKeyDto(
    string Kty,
    string Use,
    string Alg,
    string Kid,
    string N,
    string E);

public interface IJwtTokenService
{
    TokenPairResult GenerateTokenPair(
        Guid tenantId,
        Guid userId,
        string email,
        string fullName,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions);

    string HashRefreshToken(string rawRefreshToken);
    JwkPublicKeyDto GetPublicJwk();
}
