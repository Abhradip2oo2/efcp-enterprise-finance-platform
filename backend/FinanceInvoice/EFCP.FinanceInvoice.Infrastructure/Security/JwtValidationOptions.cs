namespace EFCP.FinanceInvoice.Infrastructure.Security;

public sealed class JwtValidationOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "https://identity.efcp.local";
    public string Audience { get; set; } = "efcp-platform";
    public string? JwksUri { get; set; } = "http://localhost:5101/.well-known/jwks.json";
    public string? PublicKeyPem { get; set; }
}
