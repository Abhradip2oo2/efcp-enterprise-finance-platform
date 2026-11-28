using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Common.Models;

namespace EFCP.IdentityCompliance.Application.Features.Compliance;

public interface IComplianceService
{
    Task<PagedResult<AuditLogDto>> SearchAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken);
    Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken);
    Task MarkNotificationAsReadAsync(Guid notificationId, CancellationToken cancellationToken);
}

public sealed class ComplianceService : IComplianceService
{
    private readonly IComplianceRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public ComplianceService(
        IComplianceRepository repository,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<AuditLogDto>> SearchAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken)
    {
        var normalized = query with
        {
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 100)
        };
        return _repository.SearchAuditLogsAsync(normalized, cancellationToken);
    }

    public Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");
        return _repository.GetUserNotificationsAsync(
            userId,
            unreadOnly,
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 100),
            cancellationToken);
    }

    public async Task MarkNotificationAsReadAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");
        var notification = await _repository.GetNotificationByIdAsync(notificationId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("Notification not found.");

        notification.MarkAsRead(_dateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
