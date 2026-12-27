using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using BTL_QLGiaoHangDoAn.Infrastructure.Caching;
using StackExchange.Redis;

namespace BTL_QLGiaoHangDoAn.Services;

public class NotificationBackgroundWorker : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly INotificationQueue _queue;
    private readonly RedisConnectionManager _redisManager;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly INotificationRealtimeSender _realtimeSender;
    private readonly ILogger<NotificationBackgroundWorker> _logger;
    private readonly string _consumerName = $"worker-{Environment.MachineName}-{Environment.ProcessId}";

    public NotificationBackgroundWorker(
        INotificationQueue queue,
        RedisConnectionManager redisManager,
        IServiceScopeFactory scopeFactory,
        INotificationRealtimeSender realtimeSender,
        ILogger<NotificationBackgroundWorker> logger)
    {
        _queue = queue;
        _redisManager = redisManager;
        _scopeFactory = scopeFactory;
        _realtimeSender = realtimeSender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NotificationBackgroundWorker đã khởi động (Redis Streams + Channel fallback).");

        try
        {
            var fallbackTask = RunInMemoryFallbackLoopAsync(stoppingToken);
            var redisStreamTask = RunRedisStreamLoopAsync(stoppingToken);

            await Task.WhenAll(fallbackTask, redisStreamTask);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dừng worker bình thường khi host shutdown.
        }
        finally
        {
            _logger.LogInformation("NotificationBackgroundWorker đã dừng an toàn.");
        }
    }

    private async Task RunInMemoryFallbackLoopAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in _queue.DequeueAllAsync(stoppingToken))
            {
                await ProcessNotificationAsync(message, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dừng vòng lặp bình thường khi ứng dụng shutdown.
        }
    }

    private async Task RunRedisStreamLoopAsync(CancellationToken stoppingToken)
    {
        var streamKey = _redisManager.Settings.NotificationStreamKey;
        var groupName = _redisManager.Settings.NotificationConsumerGroup;
        var groupEnsured = false;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var db = _redisManager.GetDatabase();
                if (db is null)
                {
                    groupEnsured = false;
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }

                if (!groupEnsured)
                {
                    try
                    {
                        await db.StreamCreateConsumerGroupAsync(streamKey, groupName, "0-0", createStream: true);
                    }
                    catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
                    {
                        // Consumer group đã tồn tại.
                    }
                    groupEnsured = true;
                }

                // 1. Đọc message mới từ Stream
                var entries = await db.StreamReadGroupAsync(streamKey, groupName, _consumerName, ">", count: 20);
                foreach (var entry in entries)
                {
                    if (stoppingToken.IsCancellationRequested) break;
                    await HandleRedisEntryAsync(db, streamKey, groupName, entry, stoppingToken);
                }

                // 2. Thu hồi và xử lý lại message pending (nếu worker trước gặp lỗi chưa ACK sau 30 giây)
                if (stoppingToken.IsCancellationRequested) break;
                var pending = await db.StreamPendingMessagesAsync(streamKey, groupName, 10, _consumerName);
                var staleIds = pending.Where(p => p.IdleTimeInMilliseconds > 30_000).Select(p => p.MessageId).ToArray();
                if (staleIds.Length > 0)
                {
                    var claimed = await db.StreamClaimAsync(streamKey, groupName, _consumerName, 30_000, staleIds);
                    foreach (var entry in claimed)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        await HandleRedisEntryAsync(db, streamKey, groupName, entry, stoppingToken);
                    }
                }

                if (entries.Length == 0)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi đọc Redis Stream Notification. Sẽ thử lại sau 5 giây.");
                groupEnsured = false;
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task HandleRedisEntryAsync(
        IDatabase db,
        string streamKey,
        string groupName,
        StreamEntry entry,
        CancellationToken stoppingToken)
    {
        var payload = entry["payload"].ToString();
        var messageId = entry["messageId"].ToString();

        if (string.IsNullOrWhiteSpace(payload))
        {
            await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
            return;
        }

        var message = JsonSerializer.Deserialize<NotificationMessage>(payload, JsonOptions);
        if (message is null)
        {
            await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
            return;
        }

        // Chống xử lý trùng bằng Redis deduplication key (TTL 24 giờ)
        var dedupKey = $"{_redisManager.Settings.InstanceName}notif:processed:{messageId}";
        var acquired = await db.StringSetAsync(dedupKey, "1", TimeSpan.FromHours(24), When.NotExists);
        if (!acquired)
        {
            await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
            return;
        }

        var saved = await ProcessNotificationAsync(message, stoppingToken);
        if (saved)
        {
            await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
        }
        else
        {
            // Cho phép retry nếu lưu DB thất bại
            await db.KeyDeleteAsync(dedupKey);
        }
    }

    private async Task<bool> ProcessNotificationAsync(NotificationMessage message, CancellationToken stoppingToken)
    {
        ThongBao? savedNotification = null;

        // Bước 1: Lưu thông báo vào SQL Server
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

            var entity = new ThongBao
            {
                NguoiDungId = message.NguoiDungId,
                TieuDe = message.TieuDe,
                NoiDung = message.NoiDung,
                LoaiThongBao = message.LoaiThongBao,
                DaDoc = false,
                NgayTao = message.CreatedAt
            };

            savedNotification = await repository.AddAsync(entity, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Lỗi lưu thông báo vào Database cho NguoiDungId={NguoiDungId}, MessageId={MessageId}.",
                message.NguoiDungId,
                message.MessageId);
            return false;
        }

        // Bước 2: Phát sự kiện realtime qua SignalR
        try
        {
            var dto = new NotificationDto
            {
                ThongBaoId = savedNotification.ThongBaoId,
                TieuDe = savedNotification.TieuDe,
                NoiDung = savedNotification.NoiDung,
                LoaiThongBao = savedNotification.LoaiThongBao,
                DaDoc = savedNotification.DaDoc,
                NgayTao = savedNotification.NgayTao
            };

            await _realtimeSender.SendToUserAsync(savedNotification.NguoiDungId, dto, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Đã lưu ThongBaoId={ThongBaoId} nhưng gửi SignalR thất bại cho NguoiDungId={NguoiDungId}.",
                savedNotification.ThongBaoId,
                savedNotification.NguoiDungId);
        }

        return true;
    }
}
