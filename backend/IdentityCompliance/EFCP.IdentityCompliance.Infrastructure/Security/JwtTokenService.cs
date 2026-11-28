using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EFCP.IdentityCompliance.Infrastructure.Security;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly RsaKeyProvider _keyProvider;
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTime;

    public JwtTokenService(
        RsaKeyProvider keyProvider,
        IOptions<JwtOptions> options,
        IDateTimeProvider dateTime)
    {
        _keyProvider = keyProvider;
        _options = options.Value;
        _dateTime = dateTime;
    }

    public TokenPairResult GenerateTokenPair(
        Guid tenantId,
        Guid userId,
        string email,
        string fullName,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions)
    {
        var utcNow = _dateTime.UtcNow;
        var accessExpires = utcNow.AddMinutes(_options.AccessTokenMinutes);
        var refreshExpires = utcNow.AddDays(_options.RefreshTokenDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("name", fullName),
            new("tenant_id", tenantId.ToString())
        };

        if (departmentId.HasValue)
            claims.Add(new Claim("department_id", departmentId.Value.ToString()));

        foreach (var role in roles.Distinct(StringComparer.Ordinal))
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var perm in permissions.Distinct(StringComparer.Ordinal))
            claims.Add(new Claim("perm", perm));

        var credentials = new SigningCredentials(_keyProvider.SigningKey, SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: accessExpires,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var rawRefreshToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        var refreshHash = HashRefreshToken(rawRefreshToken);

        return new TokenPairResult(
            accessToken,
            accessExpires,
            rawRefreshToken,
            refreshHash,
            refreshExpires);
    }

    public string HashRefreshToken(string rawRefreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken));
        return Convert.ToHexString(bytes);
    }

    public JwkPublicKeyDto GetPublicJwk() => _keyProvider.ExportPublicJwk();
}
