namespace BTL_QLGiaoHangDoAn.Application.Common;

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Preparing = "Preparing";
    public const string ReadyForPickup = "ReadyForPickup";
    public const string Delivering = "Delivering";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class OrderDefaults
{
    public const decimal DefaultShippingFee = 15000m;
}
