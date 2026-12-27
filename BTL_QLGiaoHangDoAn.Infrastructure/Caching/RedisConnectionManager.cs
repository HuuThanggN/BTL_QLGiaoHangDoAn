using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Caching;

public sealed class RedisConnectionManager : IDisposable
{
    private readonly RedisSettings _settings;
    private readonly ILogger<RedisConnectionManager> _logger;
    private readonly Lazy<IConnectionMultiplexer?> _lazyConnection;

    public RedisConnectionManager(
        IOptions<RedisSettings> options,
        ILogger<RedisConnectionManager> logger)
    {
        _settings = options.Value;
        _logger = logger;
        _lazyConnection = new Lazy<IConnectionMultiplexer?>(CreateConnection);
    }

    public RedisSettings Settings => _settings;

    public bool IsEnabled => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.ConnectionString);

    public IConnectionMultiplexer? Connection => IsEnabled ? _lazyConnection.Value : null;

    public bool IsConnected => Connection is { IsConnected: true };

    public IDatabase? GetDatabase()
        => IsConnected ? Connection!.GetDatabase() : null;

    private IConnectionMultiplexer? CreateConnection()
    {
        try
        {
            var configOptions = ConfigurationOptions.Parse(_settings.ConnectionString);
            configOptions.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(configOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không thể khởi tạo kết nối Redis. Hệ thống sẽ chạy ở chế độ fallback.");
            return null;
        }
    }

    public void Dispose()
    {
        if (_lazyConnection.IsValueCreated && _lazyConnection.Value is not null)
        {
            _lazyConnection.Value.Dispose();
        }
    }
}
