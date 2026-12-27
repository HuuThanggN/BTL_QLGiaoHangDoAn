using BTL_QLGiaoHangDoAn.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BTL_QLGiaoHangDoAn.HealthChecks;

public class SqlServerHealthCheck : IHealthCheck
{
    private readonly AppDbContext _dbContext;

    public SqlServerHealthCheck(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("SQL Server kết nối bình thường.")
                : HealthCheckResult.Unhealthy("Không thể kết nối đến SQL Server.");
        }
        catch
        {
            return HealthCheckResult.Unhealthy("Lỗi khi kiểm tra kết nối SQL Server.");
        }
    }
}
