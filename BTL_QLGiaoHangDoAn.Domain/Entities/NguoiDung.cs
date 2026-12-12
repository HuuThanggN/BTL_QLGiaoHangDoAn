using BTL_QLGiaoHangDoAn.Domain.Common;

namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class NguoiDung : ISoftDelete
{
    public int NguoiDungId { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public string? AnhDaiDien { get; set; }
    public bool TrangThai { get; set; } = true;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public NhaHang? NhaHang { get; set; }
    public NguoiGiaoHang? NguoiGiaoHang { get; set; }
    public ICollection<PhienLamMoi> PhienLamMois { get; set; } = new List<PhienLamMoi>();
    public ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
    public ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
    public ICollection<NhatKyHeThong> NhatKyHeThongs { get; set; } = new List<NhatKyHeThong>();
}
