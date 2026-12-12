namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class GiaoHang
{
    public int GiaoHangId { get; set; }
    public int DonHangId { get; set; }
    public int? NguoiGiaoHangId { get; set; }
    public string TrangThaiGiaoHang { get; set; } = string.Empty;
    public string? LyDoTuChoi { get; set; }
    public string? LyDoThatBai { get; set; }
    public DateTime? ThoiGianPhanCong { get; set; }
    public DateTime? ThoiGianChapNhan { get; set; }
    public DateTime? ThoiGianLayHang { get; set; }
    public DateTime? ThoiGianGiaoThanhCong { get; set; }

    // Navigation properties
    public DonHang DonHang { get; set; } = null!;
    public NguoiGiaoHang? NguoiGiaoHang { get; set; }
    public ICollection<LichSuViTriGiaoHang> LichSuViTriGiaoHangs { get; set; } = new List<LichSuViTriGiaoHang>();
}
