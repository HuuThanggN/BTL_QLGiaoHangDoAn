using Microsoft.Extensions.DependencyInjection;

namespace BTL_QLGiaoHangDoAn.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Đăng ký các Application Services tại đây ở các nhiệm vụ tiếp theo.
        return services;
    }
}
