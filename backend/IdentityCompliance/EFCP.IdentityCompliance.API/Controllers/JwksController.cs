using EFCP.IdentityCompliance.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.IdentityCompliance.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class JwksController : ControllerBase
{
    private readonly IJwtTokenService _jwtTokenService;

    public JwksController(IJwtTokenService jwtTokenService)
    {
        _jwtTokenService = jwtTokenService;
    }

    [HttpGet("/.well-known/jwks.json")]
    public IActionResult GetJwks()
    {
        var jwk = _jwtTokenService.GetPublicJwk();
        return Ok(new
        {
            keys = new[]
            {
                new
                {
                    kty = jwk.Kty,
                    use = jwk.Use,
                    alg = jwk.Alg,
                    kid = jwk.Kid,
                    n = jwk.N,
                    e = jwk.E
                }
            }
        });
    }
}
