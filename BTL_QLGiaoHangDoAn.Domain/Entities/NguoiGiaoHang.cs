using BTL_QLGiaoHangDoAn.Domain.Common;

namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class NguoiGiaoHang : ISoftDelete
{
    public int NguoiGiaoHangId { get; set; }
    public int NguoiDungId { get; set; }
    public string? BienSoXe { get; set; }
    public string? LoaiPhuongTien { get; set; }
    public bool TrangThaiHoatDong { get; set; } = true;
    public DateTime NgayTao { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public NguoiDung NguoiDung { get; set; } = null!;
    public ICollection<GiaoHang> GiaoHangs { get; set; } = new List<GiaoHang>();
}
