using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using EFCP.IdentityCompliance.Application.Features.Organization;
using FluentAssertions;

namespace EFCP.IdentityCompliance.Tests;

public class IdentityOrganizationAndIsolationTests : IClassFixture<IdentityWebAppFactory>
{
    private readonly IdentityWebAppFactory _factory;

    public IdentityOrganizationAndIsolationTests(IdentityWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CrossTenant_Access_Should_Return_404_And_Isolate_Listings()
    {
        var clientA = _factory.CreateClient();
        var clientB = _factory.CreateClient();

        // Register Tenant A
        var authA = await RegisterTenantAsync(clientA, "Tenant Alpha", "tenant-alpha", "alpha@alpha.com");
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);

        // Tenant A creates Department & User
        var deptRes = await clientA.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest("Procurement", "PROC", null));
        deptRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var deptA = (await deptRes.Content.ReadFromJsonAsync<DepartmentDto>())!;

        var userRes = await clientA.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "emp.a@alpha.com", "Employee Alpha", "StrongPass@2026", deptA.Id, ["Employee"]));
        userRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var userA = (await userRes.Content.ReadFromJsonAsync<UserDto>())!;

        // Register Tenant B
        var authB = await RegisterTenantAsync(clientB, "Tenant Beta", "tenant-beta", "beta@beta.com");
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);

        // Tenant B cannot fetch or update Tenant A's user or department
        (await clientB.GetAsync($"/api/v1/users/{userA.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await clientB.PutAsJsonAsync($"/api/v1/users/{userA.Id}", new UpdateUserRequest("Hacked", null))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await clientB.PutAsJsonAsync($"/api/v1/departments/{deptA.Id}", new UpdateDepartmentRequest("Hacked", null, true))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Tenant B user list and audit logs contain only Tenant B data
        var usersB = await clientB.GetFromJsonAsync<PagedResult<UserDto>>("/api/v1/users");
        usersB!.Items.Should().ContainSingle(u => u.Email == "beta@beta.com");
        usersB.Items.Should().NotContain(u => u.Email == "emp.a@alpha.com");

        var auditsB = await clientB.GetFromJsonAsync<PagedResult<AuditLogDto>>("/api/v1/audit-logs");
        auditsB!.Items.Should().NotContain(a => a.EntityId == userA.Id.ToString());
    }

    [Fact]
    public async Task User_Lifecycle_Deactivation_Rbac_And_AuditLog_Should_Work()
    {
        var adminClient = _factory.CreateClient();
        var auth = await RegisterTenantAsync(adminClient, "Gamma Corp", "gamma-corp", "admin@gamma.com");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        // Create employee
        var createRes = await adminClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "emp@gamma.com", "Gamma Employee", "StrongPass@2026", null, ["Employee"]));
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var employee = (await createRes.Content.ReadFromJsonAsync<UserDto>())!;

        // Employee logs in and receives 403 on admin-only endpoints
        var empClient = _factory.CreateClient();
        var empLogin = await empClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("gamma-corp", "emp@gamma.com", "StrongPass@2026"));
        empLogin.StatusCode.Should().Be(HttpStatusCode.OK);
        var empAuth = (await empLogin.Content.ReadFromJsonAsync<AuthResponseDto>())!;
        empClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empAuth.AccessToken);

        (await empClient.GetAsync("/api/v1/users")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await empClient.GetAsync("/api/v1/audit-logs")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Admin deactivates employee -> employee login & refresh immediately fail
        var deactivateRes = await adminClient.PatchAsJsonAsync($"/api/v1/users/{employee.Id}/status", new ChangeUserStatusRequest(false));
        deactivateRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await empClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("gamma-corp", "emp@gamma.com", "StrongPass@2026")))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await empClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(empAuth.RefreshToken)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Audit logs recorded UserCreated and UserDeactivated
        var audits = await adminClient.GetFromJsonAsync<PagedResult<AuditLogDto>>("/api/v1/audit-logs?entityType=User");
        audits!.Items.Should().Contain(a => a.Action == "UserCreated" && a.EntityId == employee.Id.ToString());
        audits.Items.Should().Contain(a => a.Action == "UserDeactivated" && a.EntityId == employee.Id.ToString());
    }

    private static async Task<AuthResponseDto> RegisterTenantAsync(HttpClient client, string name, string slug, string email)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/register-organization",
            new RegisterOrganizationRequest(name, slug, "27", "Org Admin", email, "StrongPass@2026"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<AuthResponseDto>())!;
    }
}
