using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface INotificationRealtimeSender
{
    Task SendToUserAsync(int nguoiDungId, NotificationDto notification, CancellationToken cancellationToken = default);
}
