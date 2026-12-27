using System.Threading.Channels;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Notifications;

public class NotificationQueue : INotificationQueue
{
    private readonly Channel<NotificationMessage> _channel;

    public NotificationQueue()
    {
        _channel = Channel.CreateBounded<NotificationMessage>(new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public ValueTask EnqueueAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<NotificationMessage> DequeueAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}
