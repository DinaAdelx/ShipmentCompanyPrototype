using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Entities;

namespace ShipmentERP.API.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}

public class SignalRNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<NotificationHub> _hub;
    public SignalRNotificationService(IHubContext<NotificationHub> hub) => _hub = hub;

    public async Task BroadcastAsync(Notification notification, CancellationToken ct = default)
    {
        await _hub.Clients.All.SendAsync("NotificationReceived", new
        {
            notification.Id,
            Type = notification.Type.ToString(),
            notification.Title,
            notification.Message,
            notification.TargetDepartmentId,
            notification.RelatedEntityType,
            notification.RelatedEntityId,
            notification.CreatedAt
        }, ct);
    }
}
