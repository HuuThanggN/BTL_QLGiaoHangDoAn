using BTL_QLGiaoHangDoAn.Infrastructure.Caching;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BTL_QLGiaoHangDoAn.HealthChecks;

public class RedisHealthCheck : IHealthCheck
{
    private readonly RedisConnectionManager _connectionManager;

    public RedisHealthCheck(RedisConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_connectionManager.IsEnabled)
        {
            return HealthCheckResult.Degraded("Redis đang bị tắt theo cấu hình (chạy chế độ fallback).");
        }

        var db = _connectionManager.GetDatabase();
        if (db is null)
        {
            return HealthCheckResult.Degraded("Redis chưa kết nối được (hệ thống vẫn hoạt động bình thường với fallback).");
        }

        try
        {
            var latency = await db.PingAsync();
            return HealthCheckResult.Healthy($"Redis kết nối bình thường (Ping: {Math.Round(latency.TotalMilliseconds, 1)}ms).");
        }
        catch
        {
            return HealthCheckResult.Degraded("Không thể Ping Redis (đang chạy fallback).");
        }
    }
}
