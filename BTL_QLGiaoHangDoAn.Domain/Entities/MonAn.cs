using BTL_QLGiaoHangDoAn.Domain.Common;

namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class MonAn : ISoftDelete
{
    public int MonAnId { get; set; }
    public int ThucDonId { get; set; }
    public int DanhMucMonAnId { get; set; }
    public string TenMonAn { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public decimal DonGia { get; set; }
    public string? AnhMonAn { get; set; }
    public bool TrangThai { get; set; } = true;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public ThucDon ThucDon { get; set; } = null!;
    public DanhMucMonAn DanhMucMonAn { get; set; } = null!;
    public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
}
