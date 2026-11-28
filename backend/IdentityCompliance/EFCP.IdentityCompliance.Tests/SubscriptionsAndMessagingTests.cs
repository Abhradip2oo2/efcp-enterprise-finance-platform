using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.Contracts.Events.Identity;
using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using EFCP.IdentityCompliance.Application.Features.Subscriptions;
using EFCP.IdentityCompliance.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.IdentityCompliance.Tests;

public class SubscriptionsAndMessagingTests : IClassFixture<IdentityWebAppFactory>
{
    private readonly IdentityWebAppFactory _factory;

    public SubscriptionsAndMessagingTests(IdentityWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Subscriptions_Upgrade_And_Internal_Entitlements_Should_Work()
    {
        var client = _factory.CreateClient();
        var regRes = await client.PostAsJsonAsync("/api/v1/auth/register-organization",
            new RegisterOrganizationRequest("Sub Org", "sub-org", "27", "Sub Admin", "sub@org.com", "StrongPass@2026"));
        var auth = (await regRes.Content.ReadFromJsonAsync<AuthResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var plans = await client.GetFromJsonAsync<IReadOnlyList<SubscriptionPlanDto>>("/api/v1/subscriptions/plans");
        plans!.Should().HaveCount(3);

        var upgradeRes = await client.PutAsJsonAsync("/api/v1/subscriptions/current", new ChangeSubscriptionPlanRequest("PRO"));
        upgradeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedSub = (await upgradeRes.Content.ReadFromJsonAsync<TenantSubscriptionDto>())!;
        updatedSub.PlanCode.Should().Be("PRO");
        updatedSub.MaxMonthlyInvoices.Should().Be(1000);

        // Internal endpoint rejects missing API key and succeeds with valid key
        (await client.GetAsync($"/api/v1/internal/tenants/{auth.User.TenantId}/entitlements"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var internalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/internal/tenants/{auth.User.TenantId}/entitlements");
        internalReq.Headers.Add("X-Internal-Api-Key", "efcp-internal-dev-key-change-in-prod");
        var internalRes = await client.SendAsync(internalReq);
        internalRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var ent = (await internalRes.Content.ReadFromJsonAsync<TenantEntitlementDto>())!;
        ent.PlanCode.Should().Be("PRO");
    }

    [Fact]
    public async Task FinanceEventProcessor_Should_Create_Audit_And_Notification_Idempotently()
    {
        var client = _factory.CreateClient();
        var regRes = await client.PostAsJsonAsync("/api/v1/auth/register-organization",
            new RegisterOrganizationRequest("Event Org", "event-org", "27", "Ev Admin", "ev@org.com", "StrongPass@2026"));
        var auth = (await regRes.Content.ReadFromJsonAsync<AuthResponseDto>())!;

        var envelope = new IntegrationEventEnvelope<InvoiceSubmittedV1>(
            Guid.NewGuid(),
            FinanceEventTypes.InvoiceSubmittedV1,
            DateTime.UtcNow,
            auth.User.TenantId,
            auth.User.UserId,
            "corr-evt-1",
            1,
            new InvoiceSubmittedV1(Guid.NewGuid(), auth.User.TenantId, "INV-EVT-1", 11800m, auth.User.UserId, "OrganizationAdmin", null));
        var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        using (var scope = _factory.Services.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<IFinanceEventProcessor>();
            await processor.ProcessAsync(FinanceEventTypes.InvoiceSubmittedV1, json, CancellationToken.None);
            // Replay same eventId -> must be deduplicated cleanly
            await processor.ProcessAsync(FinanceEventTypes.InvoiceSubmittedV1, json, CancellationToken.None);
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var notifications = await client.GetFromJsonAsync<PagedResult<NotificationDto>>("/api/v1/notifications");
        notifications!.Items.Count(n => n.Message.Contains("INV-EVT-1")).Should().Be(1);

        var audits = await client.GetFromJsonAsync<PagedResult<AuditLogDto>>("/api/v1/audit-logs?action=InvoiceSubmitted");
        audits!.Items.Count(a => a.CorrelationId == "corr-evt-1").Should().Be(1);
    }
}
