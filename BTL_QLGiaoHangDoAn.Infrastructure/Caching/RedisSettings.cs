namespace BTL_QLGiaoHangDoAn.Infrastructure.Caching;

public class RedisSettings
{
    public const string SectionName = "RedisSettings";

    public bool Enabled { get; set; } = true;
    public string ConnectionString { get; set; } = "localhost:6379,abortConnect=false,connectTimeout=1000,syncTimeout=1000";
    public string InstanceName { get; set; } = "fooddelivery:";
    public bool EnableSignalRBackplane { get; set; } = false;
    public int DefaultCacheExpirationMinutes { get; set; } = 5;
    public int DashboardCacheExpirationSeconds { get; set; } = 60;
    public string NotificationStreamKey { get; set; } = "fooddelivery:notifications:stream";
    public string NotificationConsumerGroup { get; set; } = "fooddelivery-workers";
}
