using BTL_QLGiaoHangDoAn.Domain.Common;

namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class NhaHang : ISoftDelete
{
    public int NhaHangId { get; set; }
    public int NguoiDungId { get; set; }
    public string TenNhaHang { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string DiaChi { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? AnhDaiDien { get; set; }
    public TimeOnly? GioMoCua { get; set; }
    public TimeOnly? GioDongCua { get; set; }
    public bool TrangThai { get; set; } = true;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public NguoiDung NguoiDung { get; set; } = null!;
    public ICollection<ThucDon> ThucDons { get; set; } = new List<ThucDon>();
    public ICollection<DanhMucMonAn> DanhMucMonAns { get; set; } = new List<DanhMucMonAn>();
    public ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
}
