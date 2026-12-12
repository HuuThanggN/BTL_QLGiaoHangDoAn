using BTL_QLGiaoHangDoAn.Domain.Common;

namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class ThucDon : ISoftDelete
{
    public int ThucDonId { get; set; }
    public int NhaHangId { get; set; }
    public string TenThucDon { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public bool TrangThai { get; set; } = true;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public NhaHang NhaHang { get; set; } = null!;
    public ICollection<MonAn> MonAns { get; set; } = new List<MonAn>();
}
