namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class NhatKyHeThong
{
    public int NhatKyHeThongId { get; set; }
    public int? NguoiDungId { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string? BangDuLieu { get; set; }
    public string? KhoaBanGhi { get; set; }
    public string? MoTa { get; set; }
    public string? DiaChiIP { get; set; }
    public DateTime ThoiGian { get; set; }

    // Navigation properties
    public NguoiDung? NguoiDung { get; set; }
}
