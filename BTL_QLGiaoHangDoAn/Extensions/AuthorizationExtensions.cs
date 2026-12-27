using BTL_QLGiaoHangDoAn.Application.Common;

namespace BTL_QLGiaoHangDoAn.Extensions;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AppPolicies.AdminOnly, policy =>
                policy.RequireRole(AppRoles.Admin));

            options.AddPolicy(AppPolicies.RestaurantOnly, policy =>
                policy.RequireRole(AppRoles.Restaurant));

            options.AddPolicy(AppPolicies.ShipperOnly, policy =>
                policy.RequireRole(AppRoles.Shipper));

            options.AddPolicy(AppPolicies.CustomerOnly, policy =>
                policy.RequireRole(AppRoles.Customer));

            options.AddPolicy(AppPolicies.AuthenticatedUser, policy =>
                policy.RequireAuthenticatedUser());

            options.AddPolicy(AppPolicies.RestaurantOrAdmin, policy =>
                policy.RequireRole(AppRoles.Restaurant, AppRoles.Admin));

            options.AddPolicy(AppPolicies.ShipperOrAdmin, policy =>
                policy.RequireRole(AppRoles.Shipper, AppRoles.Admin));

            options.AddPolicy(AppPolicies.CustomerOrAdmin, policy =>
                policy.RequireRole(AppRoles.Customer, AppRoles.Admin));

            options.AddPolicy(AppPolicies.AdminOrCustomer, policy =>
                policy.RequireRole(AppRoles.Admin, AppRoles.Customer));

            options.AddPolicy(AppPolicies.CustomerRestaurantOrAdmin, policy =>
                policy.RequireRole(AppRoles.Customer, AppRoles.Restaurant, AppRoles.Admin));
        });

        return services;
    }
}
