using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface INotificationQueue
{
    ValueTask EnqueueAsync(NotificationMessage message, CancellationToken cancellationToken = default);
    IAsyncEnumerable<NotificationMessage> DequeueAllAsync(CancellationToken cancellationToken);
}
