using System.Security.Claims;
using System.Security.Cryptography;
using EFCP.FinanceInvoice.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EFCP.FinanceInvoice.API.Security;

public sealed class ConfigureJwtBearerOptions : IConfigureNamedOptions<JwtBearerOptions>, IDisposable
{
    private readonly JwtValidationOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly object _lock = new();
    private RSA? _staticRsa;
    private IList<SecurityKey>? _cachedJwksKeys;
    private DateTime _cacheExpiresUtc = DateTime.MinValue;

    public ConfigureJwtBearerOptions(
        IOptions<JwtValidationOptions> options,
        IHttpClientFactory httpClientFactory)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        if (name != JwtBearerDefaults.AuthenticationScheme)
            return;

        options.MapInboundClaims = false;

        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "email",
            RoleClaimType = ClaimTypes.Role
        };

        if (!string.IsNullOrWhiteSpace(_options.PublicKeyPem))
        {
            _staticRsa = RSA.Create();
            _staticRsa.ImportFromPem(_options.PublicKeyPem);
            validationParams.IssuerSigningKey = new RsaSecurityKey(_staticRsa);
        }
        else if (!string.IsNullOrWhiteSpace(_options.JwksUri))
        {
            validationParams.IssuerSigningKeyResolver = (_, _, _, _) => ResolveKeysFromJwks();
        }

        options.TokenValidationParameters = validationParams;
    }

    public void Configure(JwtBearerOptions options) => Configure(JwtBearerDefaults.AuthenticationScheme, options);

    private IEnumerable<SecurityKey> ResolveKeysFromJwks()
    {
        var now = DateTime.UtcNow;
        if (_cachedJwksKeys is not null && now < _cacheExpiresUtc)
            return _cachedJwksKeys;

        lock (_lock)
        {
            if (_cachedJwksKeys is not null && now < _cacheExpiresUtc)
                return _cachedJwksKeys;

            var client = _httpClientFactory.CreateClient("JwksClient");
            var jwksJson = client.GetStringAsync(_options.JwksUri).GetAwaiter().GetResult();
            var keySet = new JsonWebKeySet(jwksJson);
            _cachedJwksKeys = keySet.GetSigningKeys();
            _cacheExpiresUtc = now.AddMinutes(5);
            return _cachedJwksKeys;
        }
    }

    public void Dispose() => _staticRsa?.Dispose();
}
