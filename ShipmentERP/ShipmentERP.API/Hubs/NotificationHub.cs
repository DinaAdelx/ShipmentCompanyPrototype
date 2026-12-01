using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Entities;

namespace ShipmentERP.API.Hubs;

[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var deptId = Context.User?.FindFirstValue("departmentId");

        if (!string.IsNullOrEmpty(userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

        if (!string.IsNullOrEmpty(deptId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"dept:{deptId}");

        await base.OnConnectedAsync();
    }
}

public class SignalRNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<NotificationHub> _hub;
    public SignalRNotificationService(IHubContext<NotificationHub> hub) => _hub = hub;

    public async Task BroadcastAsync(Notification notification, CancellationToken ct = default)
    {
        var payload = new
        {
            notification.Id,
            Type = notification.Type.ToString(),
            notification.Title,
            notification.Message,
            notification.TargetUserId,
            notification.TargetDepartmentId,
            notification.RelatedEntityType,
            notification.RelatedEntityId,
            notification.CreatedAt
        };

        if (notification.TargetUserId.HasValue)
        {
            await _hub.Clients.Group($"user:{notification.TargetUserId.Value}")
                .SendAsync("NotificationReceived", payload, ct);
        }
        else if (notification.TargetDepartmentId.HasValue)
        {
            await _hub.Clients.Group($"dept:{notification.TargetDepartmentId.Value}")
                .SendAsync("NotificationReceived", payload, ct);
        }
        else
        {
            await _hub.Clients.All.SendAsync("NotificationReceived", payload, ct);
        }
    }
}
