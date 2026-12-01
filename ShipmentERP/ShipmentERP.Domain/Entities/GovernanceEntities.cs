using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Entities;

public class ApprovalPolicy : BaseEntity
{
    public ApprovalEntityType EntityType { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public int RequiredRoleId { get; set; }
    public Role RequiredRole { get; set; } = null!;
    public decimal MinAmountThreshold { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ApprovalRequest : BaseEntity
{
    public ApprovalEntityType EntityType { get; set; }
    public int EntityId { get; set; }
    public string EntityReference { get; set; } = string.Empty;
    public int RequestedByUserId { get; set; }
    public int DepartmentId { get; set; }
    public int RequiredRoleId { get; set; }
    public decimal Amount { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string Summary { get; set; } = string.Empty;

    public ICollection<ApprovalHistory> History { get; set; } = new List<ApprovalHistory>();
}

public class ApprovalHistory : BaseEntity
{
    public int ApprovalRequestId { get; set; }
    public ApprovalRequest ApprovalRequest { get; set; } = null!;
    public int ActionByUserId { get; set; }
    public string ActionByName { get; set; } = string.Empty;
    public ApprovalStatus Decision { get; set; }
    public string Comments { get; set; } = string.Empty;
    public DateTime ActionAt { get; set; } = DateTime.UtcNow;
}

public class Notification : BaseEntity
{
    public int? TargetUserId { get; set; }
    public int? TargetDepartmentId { get; set; }
    public NotificationType Type { get; set; } = NotificationType.Info;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
}

public class AuditLog : BaseEntity
{
    public int? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
