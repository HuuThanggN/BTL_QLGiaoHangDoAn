using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Caching;

public class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RedisConnectionManager _connectionManager;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        RedisConnectionManager connectionManager,
        ILogger<RedisCacheService> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var db = _connectionManager.GetDatabase();
        if (db is null) return default;

        try
        {
            var value = await db.StringGetAsync(BuildKey(key));
            if (value.IsNullOrEmpty) return default;
            return JsonSerializer.Deserialize<T>(value.ToString(), JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis Cache GetAsync thất bại cho key={Key}. Chuyển sang đọc trực tiếp từ SQL Server.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        string? groupPrefix = null,
        CancellationToken cancellationToken = default)
    {
        var db = _connectionManager.GetDatabase();
        if (db is null) return;

        try
        {
            var fullKey = BuildKey(key);
            var ttl = expiration ?? TimeSpan.FromMinutes(_connectionManager.Settings.DefaultCacheExpirationMinutes);
            var json = JsonSerializer.Serialize(value, JsonOptions);

            await db.StringSetAsync(fullKey, json, ttl);

            if (!string.IsNullOrWhiteSpace(groupPrefix))
            {
                var indexKey = BuildIndexKey(groupPrefix);
                await db.SetAddAsync(indexKey, fullKey);
                await db.KeyExpireAsync(indexKey, TimeSpan.FromHours(1));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis Cache SetAsync thất bại cho key={Key}. Bỏ qua cache.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var db = _connectionManager.GetDatabase();
        if (db is null) return;

        try
        {
            await db.KeyDeleteAsync(BuildKey(key));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis Cache RemoveAsync thất bại cho key={Key}.", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var db = _connectionManager.GetDatabase();
        if (db is null) return;

        try
        {
            var indexKey = BuildIndexKey(prefix);
            var members = await db.SetMembersAsync(indexKey);
            if (members.Length > 0)
            {
                var keys = members.Select(m => (StackExchange.Redis.RedisKey)m.ToString()).ToArray();
                await db.KeyDeleteAsync(keys);
            }
            await db.KeyDeleteAsync(indexKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis Cache RemoveByPrefixAsync thất bại cho prefix={Prefix}.", prefix);
        }
    }

    private string BuildKey(string key) => $"{_connectionManager.Settings.InstanceName}{key}";
    private string BuildIndexKey(string prefix) => $"{_connectionManager.Settings.InstanceName}idx:{prefix}";
}
