namespace EFCP.IdentityCompliance.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "https://identity.efcp.local";
    public string Audience { get; set; } = "efcp-platform";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public string KeyId { get; set; } = "efcp-rs256-v1";
    /// <summary>
    /// Optional PKCS#8 / RSA private key PEM from secrets or environment variables.
    /// </summary>
    public string? PrivateKeyPem { get; set; }

    /// <summary>
    /// Allows generating an in-memory 2048-bit RSA key at startup for local dev/testing.
    /// Must remain false in Production.
    /// </summary>
    public bool AllowEphemeralKey { get; set; }
}
