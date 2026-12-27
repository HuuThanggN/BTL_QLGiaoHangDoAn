using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Infrastructure.Auth;
using BTL_QLGiaoHangDoAn.Infrastructure.Caching;
using BTL_QLGiaoHangDoAn.Infrastructure.Export;
using BTL_QLGiaoHangDoAn.Infrastructure.Notifications;
using BTL_QLGiaoHangDoAn.Infrastructure.Payments;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BTL_QLGiaoHangDoAn.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<RedisSettings>(configuration.GetSection(RedisSettings.SectionName));

        services.AddSingleton<RedisConnectionManager>();
        services.AddSingleton<ICacheService, RedisCacheService>();

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDeliveryRepository, DeliveryRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAdminReportRepository, AdminReportRepository>();
        services.AddScoped<IShipperRepository, ShipperRepository>();
        services.AddScoped<IReportExportService, ReportExportService>();

        // Giữ nguyên NotificationQueue (Channel) làm fallback và bọc bởi RedisStreamNotificationQueue.
        services.AddSingleton<NotificationQueue>();
        services.AddSingleton<INotificationQueue, RedisStreamNotificationQueue>();
        services.AddScoped<IPaymentGatewayService, SimulatedPaymentGatewayService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<ITokenService, TokenService>();

        return services;
    }
}
