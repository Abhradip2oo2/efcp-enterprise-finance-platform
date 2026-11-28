using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using EFCP.IdentityCompliance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence.Repositories;

public sealed class ComplianceRepository : IComplianceRepository
{
    private readonly IdentityDbContext _db;

    public ComplianceRepository(IdentityDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<AuditLogDto>> SearchAuditLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var q = _db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
            q = q.Where(a => a.EntityType == query.EntityType.Trim());

        if (!string.IsNullOrWhiteSpace(query.Action))
            q = q.Where(a => a.Action == query.Action.Trim());

        if (query.ActorUserId.HasValue)
            q = q.Where(a => a.ActorUserId == query.ActorUserId.Value);

        if (query.FromUtc.HasValue)
            q = q.Where(a => a.OccurredAtUtc >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            q = q.Where(a => a.OccurredAtUtc <= query.ToUtc.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(a => a.OccurredAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto(
                a.Id,
                a.ActorUserId,
                a.SourceService,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.BeforeJson,
                a.AfterJson,
                a.CorrelationId,
                a.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<PagedResult<NotificationDto>> GetUserNotificationsAsync(
        Guid userId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var q = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);

        if (unreadOnly)
            q = q.Where(n => !n.IsRead);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationDto(
                n.Id,
                n.Title,
                n.Message,
                n.Channel.ToString(),
                n.ReferenceType,
                n.ReferenceId,
                n.IsRead,
                n.ReadAtUtc,
                n.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(items, page, pageSize, total);
    }

    public Task<Notification?> GetNotificationByIdAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken) =>
        _db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, cancellationToken);
}
