using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Infrastructure.Caching;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Notifications;

public class RedisStreamNotificationQueue : INotificationQueue
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RedisConnectionManager _connectionManager;
    private readonly NotificationQueue _fallbackQueue;
    private readonly ILogger<RedisStreamNotificationQueue> _logger;

    public RedisStreamNotificationQueue(
        RedisConnectionManager connectionManager,
        NotificationQueue fallbackQueue,
        ILogger<RedisStreamNotificationQueue> logger)
    {
        _connectionManager = connectionManager;
        _fallbackQueue = fallbackQueue;
        _logger = logger;
    }

    public async ValueTask EnqueueAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var db = _connectionManager.GetDatabase();
        if (db is not null)
        {
            try
            {
                var payload = JsonSerializer.Serialize(message, JsonOptions);
                var entries = new NameValueEntry[]
                {
                    new("messageId", message.MessageId),
                    new("payload", payload)
                };

                await db.StreamAddAsync(
                    _connectionManager.Settings.NotificationStreamKey,
                    entries,
                    maxLength: 10000,
                    useApproximateMaxLength: true);

                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Ghi Redis Stream thất bại cho MessageId={MessageId}. Chuyển sang hàng đợi bộ nhớ (Channel fallback).",
                    message.MessageId);
            }
        }

        // Fallback an toàn về In-Memory Channel khi Redis chưa bật hoặc mất kết nối.
        await _fallbackQueue.EnqueueAsync(message, cancellationToken);
    }

    public IAsyncEnumerable<NotificationMessage> DequeueAllAsync(CancellationToken cancellationToken)
        => _fallbackQueue.DequeueAllAsync(cancellationToken);
}
