namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class HoaDon
{
    public int HoaDonId { get; set; }
    public int DonHangId { get; set; }
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public string? MaGiaoDich { get; set; }
    public DateTime? NgayThanhToan { get; set; }
    public DateTime? NgayHoanTien { get; set; }

    // Navigation properties
    public DonHang DonHang { get; set; } = null!;
}
