using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Domain.Enums;
using EFCP.IdentityCompliance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Messaging;

public interface IFinanceEventProcessor
{
    Task ProcessAsync(string routingKey, string payloadJson, CancellationToken cancellationToken);
}

public sealed class FinanceEventProcessor : IFinanceEventProcessor
{
    private const string ConsumerName = "IdentityCompliance.FinanceEventProcessor";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IdentityDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTime;

    public FinanceEventProcessor(
        IdentityDbContext db,
        ITenantContext tenantContext,
        IDateTimeProvider dateTime)
    {
        _db = db;
        _tenantContext = tenantContext;
        _dateTime = dateTime;
    }

    public async Task ProcessAsync(string routingKey, string payloadJson, CancellationToken cancellationToken)
    {
        using var doc = JsonDocument.Parse(payloadJson);
        var root = doc.RootElement;
        var eventId = root.GetProperty("eventId").GetGuid();
        var tenantId = root.GetProperty("tenantId").GetGuid();
        var actorUserId = root.TryGetProperty("actorUserId", out var actorProp) && actorProp.ValueKind == JsonValueKind.String
            ? actorProp.GetGuid()
            : (Guid?)null;
        var correlationId = root.TryGetProperty("correlationId", out var corrProp)
            ? corrProp.GetString() ?? Guid.NewGuid().ToString("N")
            : Guid.NewGuid().ToString("N");
        var occurredAtUtc = root.TryGetProperty("occurredAtUtc", out var occProp)
            ? occProp.GetDateTime()
            : _dateTime.UtcNow;

        if (await _db.ProcessedEvents.AnyAsync(p => p.EventId == eventId && p.ConsumerName == ConsumerName, cancellationToken))
            return;

        _tenantContext.SetTenant(tenantId);

        var (action, entityType, entityId, title, message, targetRole) = routingKey switch
        {
            FinanceEventTypes.VendorRegisteredV1 => HandleVendorRegistered(payloadJson),
            FinanceEventTypes.InvoiceSubmittedV1 => HandleInvoiceSubmitted(payloadJson),
            FinanceEventTypes.InvoiceApprovedV1 => HandleInvoiceApproved(payloadJson),
            FinanceEventTypes.InvoiceRejectedV1 => HandleInvoiceRejected(payloadJson),
            FinanceEventTypes.InvoiceChangesRequestedV1 => HandleInvoiceChangesRequested(payloadJson),
            FinanceEventTypes.InvoicePaidV1 => HandleInvoicePaid(payloadJson),
            _ => ("UnknownFinanceEvent", "IntegrationEvent", eventId.ToString(), string.Empty, string.Empty, string.Empty)
        };

        await _db.AuditLogs.AddAsync(
            new AuditLog(
                tenantId,
                actorUserId,
                "FinanceInvoice",
                action,
                entityType,
                entityId,
                null,
                root.TryGetProperty("data", out var dataProp) ? dataProp.GetRawText() : null,
                correlationId,
                occurredAtUtc),
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(title))
        {
            var recipientIds = await ResolveRecipientsAsync(targetRole, actorUserId, cancellationToken);
            foreach (var recipientId in recipientIds)
            {
                await _db.Notifications.AddAsync(
                    new Notification(tenantId, recipientId, title, message, NotificationChannel.InApp, entityType, entityId),
                    cancellationToken);
            }
        }

        await _db.ProcessedEvents.AddAsync(new ProcessedEvent(eventId, ConsumerName, _dateTime.UtcNow), cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyCollection<Guid>> ResolveRecipientsAsync(
        string targetRole,
        Guid? fallbackUserId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(targetRole))
        {
            var roleUserIds = await _db.UserRoles
                .Where(ur => ur.Role != null && ur.Role.Name == targetRole && ur.User != null && ur.User.IsActive)
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (roleUserIds.Count > 0)
                return roleUserIds;
        }

        return fallbackUserId.HasValue ? [fallbackUserId.Value] : [];
    }

    private static (string Action, string EntityType, string EntityId, string Title, string Message, string TargetRole)
        HandleVendorRegistered(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<VendorRegisteredV1>>(json, JsonOptions)!.Data;
        return ("VendorRegistered", "Vendor", ev.VendorId.ToString(),
            "New Vendor Registered",
            $"Vendor {ev.LegalName} ({ev.Gstin}) was registered and awaits verification.",
            "FinanceManager");
    }

    private static (string, string, string, string, string, string) HandleInvoiceSubmitted(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<InvoiceSubmittedV1>>(json, JsonOptions)!.Data;
        return ("InvoiceSubmitted", "Invoice", ev.InvoiceId.ToString(),
            "Invoice Pending Approval",
            $"Invoice {ev.InvoiceNumber} (₹{ev.GrandTotal:N2}) requires {ev.NextApproverRole ?? "Finance"} approval.",
            ev.NextApproverRole ?? "FinanceManager");
    }

    private static (string, string, string, string, string, string) HandleInvoiceApproved(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<InvoiceApprovedV1>>(json, JsonOptions)!.Data;
        return ("InvoiceApproved", "Invoice", ev.InvoiceId.ToString(),
            "Invoice Approved",
            $"Invoice {ev.InvoiceNumber} (₹{ev.GrandTotal:N2}) is approved and ready for payment.",
            "FinanceManager");
    }

    private static (string, string, string, string, string, string) HandleInvoiceRejected(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<InvoiceRejectedV1>>(json, JsonOptions)!.Data;
        return ("InvoiceRejected", "Invoice", ev.InvoiceId.ToString(),
            "Invoice Rejected",
            $"Invoice {ev.InvoiceNumber} was rejected: {ev.Reason}",
            "OrganizationAdmin");
    }

    private static (string, string, string, string, string, string) HandleInvoiceChangesRequested(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<InvoiceChangesRequestedV1>>(json, JsonOptions)!.Data;
        return ("InvoiceChangesRequested", "Invoice", ev.InvoiceId.ToString(),
            "Changes Requested on Invoice",
            $"Changes requested for invoice {ev.InvoiceNumber}: {ev.Comment}",
            "OrganizationAdmin");
    }

    private static (string, string, string, string, string, string) HandleInvoicePaid(string json)
    {
        var ev = JsonSerializer.Deserialize<IntegrationEventEnvelope<InvoicePaidV1>>(json, JsonOptions)!.Data;
        return ("InvoicePaid", "Invoice", ev.InvoiceId.ToString(),
            "Invoice Payment Recorded",
            $"Payment {ev.PaymentReference} of ₹{ev.Amount:N2} recorded for invoice {ev.InvoiceNumber}.",
            "OrganizationAdmin");
    }
}
