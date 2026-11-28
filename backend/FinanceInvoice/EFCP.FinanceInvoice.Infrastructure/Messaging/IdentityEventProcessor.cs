using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Identity;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace EFCP.FinanceInvoice.Infrastructure.Messaging;

public interface IIdentityEventProcessor
{
    Task ProcessAsync(string routingKey, string payloadJson, CancellationToken cancellationToken);
}

public sealed class IdentityEventProcessor : IIdentityEventProcessor
{
    private const string ConsumerName = "FinanceInvoice.IdentityEventProcessor";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTime;
    private readonly IDistributedCache _cache;

    public IdentityEventProcessor(
        FinanceDbContext db,
        ITenantContext tenantContext,
        IDateTimeProvider dateTime,
        IDistributedCache cache)
    {
        _db = db;
        _tenantContext = tenantContext;
        _dateTime = dateTime;
        _cache = cache;
    }

    public async Task ProcessAsync(string routingKey, string payloadJson, CancellationToken cancellationToken)
    {
        using var doc = JsonDocument.Parse(payloadJson);
        var root = doc.RootElement;
        var eventId = root.GetProperty("eventId").GetGuid();
        var tenantId = root.GetProperty("tenantId").GetGuid();

        if (await _db.ProcessedEvents.AnyAsync(p => p.EventId == eventId && p.ConsumerName == ConsumerName, cancellationToken))
            return;

        _tenantContext.SetTenant(tenantId);
        var utcNow = _dateTime.UtcNow;

        switch (routingKey)
        {
            case IdentityEventTypes.TenantCreatedV1:
                {
                    var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<TenantCreatedV1>>(payloadJson, JsonOptions)!.Data;
                    var existing = await _db.TenantEntitlementSnapshots.FirstOrDefaultAsync(t => t.TenantId == ev.TenantId, cancellationToken);
                    if (existing is null)
                    {
                        await _db.TenantEntitlementSnapshots.AddAsync(
                            new TenantEntitlementSnapshot(ev.TenantId, ev.GstStateCode, ev.Currency, ev.PlanCode, "Trialing", ev.MaxMonthlyInvoices, ev.AdvancedWorkflowEnabled, utcNow),
                            cancellationToken);
                    }
                    else
                    {
                        existing.Update(ev.GstStateCode, ev.Currency, ev.PlanCode, "Trialing", ev.MaxMonthlyInvoices, ev.AdvancedWorkflowEnabled, utcNow);
                    }
                    await _cache.RemoveAsync($"efcp:{ev.TenantId}:entitlements", cancellationToken);
                    break;
                }
            case IdentityEventTypes.SubscriptionUpdatedV1:
                {
                    var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<SubscriptionUpdatedV1>>(payloadJson, JsonOptions)!.Data;
                    var existing = await _db.TenantEntitlementSnapshots.FirstOrDefaultAsync(t => t.TenantId == ev.TenantId, cancellationToken);
                    if (existing is null)
                    {
                        await _db.TenantEntitlementSnapshots.AddAsync(
                            new TenantEntitlementSnapshot(ev.TenantId, ev.GstStateCode, ev.Currency, ev.PlanCode, ev.SubscriptionStatus, ev.MaxMonthlyInvoices, ev.AdvancedWorkflowEnabled, utcNow),
                            cancellationToken);
                    }
                    else
                    {
                        existing.Update(ev.GstStateCode, ev.Currency, ev.PlanCode, ev.SubscriptionStatus, ev.MaxMonthlyInvoices, ev.AdvancedWorkflowEnabled, utcNow);
                    }
                    await _cache.RemoveAsync($"efcp:{ev.TenantId}:entitlements", cancellationToken);
                    break;
                }
            case IdentityEventTypes.DepartmentUpdatedV1:
                {
                    var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<DepartmentUpdatedV1>>(payloadJson, JsonOptions)!.Data;
                    var existing = await _db.DepartmentSnapshots.FirstOrDefaultAsync(d => d.Id == ev.DepartmentId, cancellationToken);
                    if (existing is null)
                    {
                        await _db.DepartmentSnapshots.AddAsync(
                            new DepartmentSnapshot(ev.DepartmentId, ev.TenantId, ev.Name, ev.Code, ev.ManagerUserId, ev.IsActive, utcNow),
                            cancellationToken);
                    }
                    else
                    {
                        existing.Update(ev.Name, ev.Code, ev.ManagerUserId, ev.IsActive, utcNow);
                    }
                    break;
                }
        }

        await _db.ProcessedEvents.AddAsync(new ProcessedEvent(eventId, ConsumerName, utcNow), cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
