namespace BTL_QLGiaoHangDoAn.Application.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Restaurant = "Restaurant";
    public const string Shipper = "Shipper";
    public const string Customer = "Customer";
}

public static class AppPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string RestaurantOnly = "RestaurantOnly";
    public const string ShipperOnly = "ShipperOnly";
    public const string CustomerOnly = "CustomerOnly";
    public const string AuthenticatedUser = "AuthenticatedUser";

    public const string RestaurantOrAdmin = "RestaurantOrAdmin";
    public const string ShipperOrAdmin = "ShipperOrAdmin";
    public const string CustomerOrAdmin = "CustomerOrAdmin";
    public const string AdminOrCustomer = "AdminOrCustomer";
    public const string CustomerRestaurantOrAdmin = "CustomerRestaurantOrAdmin";
}
