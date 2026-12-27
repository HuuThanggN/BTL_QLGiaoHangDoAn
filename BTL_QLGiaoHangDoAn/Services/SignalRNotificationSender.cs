using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BTL_QLGiaoHangDoAn.Services;

public class SignalRNotificationSender : INotificationRealtimeSender
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationSender(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task SendToUserAsync(
        int nguoiDungId,
        NotificationDto notification,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .Group(NotificationHub.GetUserGroup(nguoiDungId))
            .SendAsync("ReceiveNotification", notification, cancellationToken);
}
