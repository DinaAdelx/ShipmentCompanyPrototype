using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Common;

public class AuditAndNotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IRealtimeNotificationService _realtime;
    private readonly IEmailNotificationAdapter _email;

    public AuditAndNotificationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IRealtimeNotificationService realtime,
        IEmailNotificationAdapter email)
    {
        _db = db;
        _currentUser = currentUser;
        _realtime = realtime;
        _email = email;
    }

    public void AddAudit(string action, string entityName, string entityId, string details)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = _currentUser.UserId,
            Username = _currentUser.Username,
            Department = _currentUser.Department,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyAsync(
        NotificationType type,
        string title,
        string message,
        int? targetDepartmentId = null,
        int? targetUserId = null,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        string? emailTo = null,
        CancellationToken ct = default)
    {
        var notif = new Notification
        {
            Type = type,
            Title = title,
            Message = message,
            TargetDepartmentId = targetDepartmentId,
            TargetUserId = targetUserId,
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId,
            CreatedBy = _currentUser.Username
        };
        _db.Notifications.Add(notif);
        await _db.SaveChangesAsync(ct);

        await _realtime.BroadcastAsync(notif, ct);

        if (!string.IsNullOrWhiteSpace(emailTo))
        {
            await _email.SendEmailAsync(emailTo, $"[ShipmentERP] {title}", message, ct);
        }
    }
}
