namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class PhienLamMoi
{
    public int PhienLamMoiId { get; set; }
    public int NguoiDungId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public DateTime NgayHetHan { get; set; }
    public DateTime? NgayThuHoi { get; set; }
    public string? TokenThayThe { get; set; }
    public string? DiaChiIP { get; set; }
    public string? ThietBi { get; set; }

    // Navigation properties
    public NguoiDung NguoiDung { get; set; } = null!;
}
