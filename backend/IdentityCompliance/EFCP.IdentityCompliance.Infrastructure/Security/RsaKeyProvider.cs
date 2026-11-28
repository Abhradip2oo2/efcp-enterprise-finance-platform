using System.Security.Cryptography;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EFCP.IdentityCompliance.Infrastructure.Security;

public sealed class RsaKeyProvider : IDisposable
{
    private readonly RSA _rsa;
    public RsaSecurityKey SigningKey { get; }
    public RsaSecurityKey ValidationKey { get; }
    public string KeyId { get; }

    public RsaKeyProvider(IOptions<JwtOptions> options)
    {
        var jwt = options.Value;
        KeyId = jwt.KeyId;
        _rsa = RSA.Create(2048);

        if (!string.IsNullOrWhiteSpace(jwt.PrivateKeyPem))
        {
            _rsa.ImportFromPem(jwt.PrivateKeyPem);
        }
        else if (!jwt.AllowEphemeralKey)
        {
            throw new InvalidOperationException(
                "Jwt:PrivateKeyPem must be configured unless Jwt:AllowEphemeralKey is enabled for local dev/testing.");
        }

        SigningKey = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        ValidationKey = new RsaSecurityKey(_rsa.ExportParameters(includePrivateParameters: false)) { KeyId = KeyId };
    }

    public JwkPublicKeyDto ExportPublicJwk()
    {
        var parameters = _rsa.ExportParameters(includePrivateParameters: false);
        return new JwkPublicKeyDto(
            Kty: "RSA",
            Use: "sig",
            Alg: SecurityAlgorithms.RsaSha256,
            Kid: KeyId,
            N: Base64UrlEncoder.Encode(parameters.Modulus!),
            E: Base64UrlEncoder.Encode(parameters.Exponent!));
    }

    public void Dispose() => _rsa.Dispose();
}
