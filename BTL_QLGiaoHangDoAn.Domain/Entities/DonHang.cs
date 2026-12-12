namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class DonHang
{
    public int DonHangId { get; set; }
    public int NguoiDungId { get; set; }
    public int NhaHangId { get; set; }
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    public decimal TongTienMonAn { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public DateTime NgayDat { get; set; }
    public DateTime? NgayCapNhat { get; set; }

    // Navigation properties
    public NguoiDung NguoiDung { get; set; } = null!;
    public NhaHang NhaHang { get; set; } = null!;
    public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
    public ICollection<GiaoHang> GiaoHangs { get; set; } = new List<GiaoHang>();
    public HoaDon? HoaDon { get; set; }
}
