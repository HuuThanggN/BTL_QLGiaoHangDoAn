namespace BTL_QLGiaoHangDoAn.Application.Common;

public static class PaymentMethods
{
    public const string COD = "COD";
    public const string Online = "Online";

    public static readonly string[] All = [COD, Online];
}

public static class PaymentStatuses
{
    public const string Unpaid = "Unpaid";
    public const string Paid = "Paid";
    public const string Failed = "Failed";
    public const string RefundPending = "RefundPending";
    public const string Refunded = "Refunded";

    public static readonly string[] All = [Unpaid, Paid, Failed, RefundPending, Refunded];
}
