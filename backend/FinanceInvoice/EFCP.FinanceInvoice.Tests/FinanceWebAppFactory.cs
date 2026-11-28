using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace EFCP.FinanceInvoice.Tests;

public sealed class FinanceWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbName = $"efcp-fin-test-{Guid.NewGuid():N}";
    private readonly RSA _rsa = RSA.Create(2048);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Issuer", "https://identity.efcp.local");
        builder.UseSetting("Jwt:Audience", "efcp-platform");
        builder.UseSetting("Jwt:PublicKeyPem", _rsa.ExportSubjectPublicKeyInfoPem());

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<FinanceDbContext>>();
            services.RemoveAll<DbContextOptions<FinanceDbContext>>();
            services.AddDbContext<FinanceDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public string MintJwt(
        Guid tenantId,
        Guid userId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions,
        Guid? departmentId = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, $"{userId:N}@test.local"),
            new("tenant_id", tenantId.ToString())
        };

        if (departmentId.HasValue)
            claims.Add(new Claim("department_id", departmentId.Value.ToString()));

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var perm in permissions)
            claims.Add(new Claim("perm", perm));

        var credentials = new SigningCredentials(new RsaSecurityKey(_rsa), SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            issuer: "https://identity.efcp.local",
            audience: "efcp-platform",
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        _rsa.Dispose();
        await base.DisposeAsync();
    }
}
