namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class ThongBao
{
    public int ThongBaoId { get; set; }
    public int NguoiDungId { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? LoaiThongBao { get; set; }
    public bool DaDoc { get; set; } = false;
    public DateTime NgayTao { get; set; }

    // Navigation properties
    public NguoiDung NguoiDung { get; set; } = null!;
}
