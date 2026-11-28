using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Domain.Entities;

namespace EFCP.IdentityCompliance.Application.Features.Compliance;

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string SourceService,
    string Action,
    string EntityType,
    string EntityId,
    string? BeforeJson,
    string? AfterJson,
    string CorrelationId,
    DateTime OccurredAtUtc);

public sealed record AuditLogQuery(
    string? EntityType,
    string? Action,
    Guid? ActorUserId,
    DateTime? FromUtc,
    DateTime? ToUtc,
    int Page = 1,
    int PageSize = 25);

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Message,
    string Channel,
    string? ReferenceType,
    string? ReferenceId,
    bool IsRead,
    DateTime? ReadAtUtc,
    DateTime CreatedAtUtc);

public interface IComplianceRepository
{
    Task<PagedResult<AuditLogDto>> SearchAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken);
    Task<PagedResult<NotificationDto>> GetUserNotificationsAsync(Guid userId, bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken);
    Task<Notification?> GetNotificationByIdAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken);
}
