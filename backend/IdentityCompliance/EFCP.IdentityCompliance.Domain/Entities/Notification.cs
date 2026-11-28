using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Enums;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class Notification : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; } = NotificationChannel.InApp;
    public string? ReferenceType { get; private set; }
    public string? ReferenceId { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }

    public User? User { get; private set; }

    private Notification() { }

    public Notification(
        Guid tenantId,
        Guid userId,
        string title,
        string message,
        NotificationChannel channel = NotificationChannel.InApp,
        string? referenceType = null,
        string? referenceId = null)
    {
        if (tenantId == Guid.Empty || userId == Guid.Empty)
            throw new DomainException("notification.invalid_target", "TenantId and UserId are required.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("notification.invalid_title", "Title is required.");

        TenantId = tenantId;
        UserId = userId;
        Title = title.Trim();
        Message = message.Trim();
        Channel = channel;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        IsRead = false;
    }

    public void MarkAsRead(DateTime utcNow)
    {
        if (IsRead)
            return;
        IsRead = true;
        ReadAtUtc = utcNow;
    }
}
