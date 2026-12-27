namespace BTL_QLGiaoHangDoAn.Application.Common;

public static class DeliveryStatuses
{
    public const string Pending = "Pending";
    public const string Assigned = "Assigned";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string PickedUp = "PickedUp";
    public const string Delivering = "Delivering";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All =
    [
        Pending, Assigned, Accepted, Rejected, PickedUp, Delivering, Delivered, Failed, Cancelled
    ];

    public static readonly string[] Active =
    [
        Pending, Assigned, Accepted, PickedUp, Delivering
    ];

    public static readonly string[] GpsAllowed =
    [
        Accepted, PickedUp, Delivering
    ];
}
