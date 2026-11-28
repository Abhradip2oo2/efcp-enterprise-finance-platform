using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Infrastructure.Persistence;
using EFCP.IdentityCompliance.Infrastructure.Persistence.Seed;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EFCP.IdentityCompliance.Tests;

public sealed class IdentityWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbName = $"efcp-id-test-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:AllowEphemeralKey", "true");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<IdentityDbContext>>();
            services.RemoveAll<DbContextOptions<IdentityDbContext>>();
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.Database.EnsureCreatedAsync();
        await IdentitySeedData.SeedCatalogAsync(db);
    }

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();
}

public class AuthAndRbacIntegrationTests : IClassFixture<IdentityWebAppFactory>
{
    private readonly IdentityWebAppFactory _factory;

    public AuthAndRbacIntegrationTests(IdentityWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Login_Me_And_Jwks_Should_Work_EndToEnd()
    {
        var client = _factory.CreateClient();
        var registerRequest = new RegisterOrganizationRequest(
            "Acme Financials",
            "acme-fin",
            "27",
            "Jane Admin",
            "jane@acme.com",
            "StrongPass@2026");

        var registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register-organization", registerRequest);
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        auth.Should().NotBeNull();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();
        auth.RefreshToken.Should().NotBeNullOrWhiteSpace();
        auth.User.Roles.Should().Contain("OrganizationAdmin");
        auth.User.Permissions.Should().Contain("audit.read");

        // Duplicate slug blocked with 409 Conflict
        var dupResponse = await client.PostAsJsonAsync("/api/v1/auth/register-organization", registerRequest);
        dupResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Login with valid credentials succeeds; wrong password returns 401
        var badLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("acme-fin", "jane@acme.com", "WrongPass@1"));
        badLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var goodLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("acme-fin", "jane@acme.com", "StrongPass@2026"));
        goodLogin.StatusCode.Should().Be(HttpStatusCode.OK);

        // Authenticated /me + RBAC probe
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var meResponse = await client.GetAsync("/api/v1/auth/me");
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var probeResponse = await client.GetAsync("/api/v1/auth/rbac-probe");
        probeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // JWKS endpoint exposes RSA public key
        var jwksResponse = await client.GetAsync("/.well-known/jwks.json");
        jwksResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var jwksJson = await jwksResponse.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(jwksJson);
        doc.RootElement.GetProperty("keys")[0].GetProperty("alg").GetString().Should().Be("RS256");
    }

    [Fact]
    public async Task Refresh_Rotation_And_Reuse_Detection_Should_Revoke_Tokens()
    {
        var client = _factory.CreateClient();
        var reg = new RegisterOrganizationRequest(
            "Beta Corp",
            "beta-corp",
            "29",
            "Bob Admin",
            "bob@beta.com",
            "StrongPass@2026");

        var regRes = await client.PostAsJsonAsync("/api/v1/auth/register-organization", reg);
        regRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstAuth = (await regRes.Content.ReadFromJsonAsync<AuthResponseDto>())!;

        // Valid rotation
        var refreshRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(firstAuth.RefreshToken));
        refreshRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotatedAuth = (await refreshRes.Content.ReadFromJsonAsync<AuthResponseDto>())!;
        rotatedAuth.RefreshToken.Should().NotBe(firstAuth.RefreshToken);

        // Replay of old rotated token triggers reuse detection (401) and revokes active tokens
        var replayRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(firstAuth.RefreshToken));
        replayRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var postReplayRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(rotatedAuth.RefreshToken));
        postReplayRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rbac_Probe_Should_Return_403_When_Permission_Missing()
    {
        var client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var employeeToken = jwtService.GenerateTokenPair(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "emp@acme.com",
            "Employee User",
            null,
            ["Employee"],
            ["invoices.create"]);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", employeeToken.AccessToken);
        var response = await client.GetAsync("/api/v1/auth/rbac-probe");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
