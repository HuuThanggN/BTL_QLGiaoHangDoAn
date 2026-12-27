namespace BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;

public class NotificationQueryParameters
{
    public bool? IsRead { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class NotificationDto
{
    public int ThongBaoId { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? LoaiThongBao { get; set; }
    public bool DaDoc { get; set; }
    public DateTime NgayTao { get; set; }
}

public class UnreadCountDto
{
    public int UnreadCount { get; set; }
}

public class NotificationMessage
{
    public string MessageId { get; init; } = Guid.NewGuid().ToString("N");
    public int NguoiDungId { get; init; }
    public string TieuDe { get; init; } = string.Empty;
    public string NoiDung { get; init; } = string.Empty;
    public string? LoaiThongBao { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
