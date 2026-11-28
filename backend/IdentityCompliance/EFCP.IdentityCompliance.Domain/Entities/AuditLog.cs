using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

/// <summary>
/// Append-only compliance audit entry. No public update or delete behaviors are exposed.
/// </summary>
public class AuditLog : ITenantEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string SourceService { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? BeforeJson { get; private set; }
    public string? AfterJson { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }

    public Tenant? Tenant { get; private set; }

    private AuditLog() { }

    public AuditLog(
        Guid tenantId,
        Guid? actorUserId,
        string sourceService,
        string action,
        string entityType,
        string entityId,
        string? beforeJson,
        string? afterJson,
        string correlationId,
        DateTime occurredAtUtc)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("audit.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(action))
            throw new DomainException("audit.invalid_action", "Action is required.");

        TenantId = tenantId;
        ActorUserId = actorUserId;
        SourceService = sourceService.Trim();
        Action = action.Trim();
        EntityType = entityType.Trim();
        EntityId = entityId.Trim();
        BeforeJson = beforeJson;
        AfterJson = afterJson;
        CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? Guid.NewGuid().ToString("N") : correlationId;
        OccurredAtUtc = occurredAtUtc;
    }
}
