namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class LichSuViTriGiaoHang
{
    public int LichSuViTriGiaoHangId { get; set; }
    public int GiaoHangId { get; set; }
    public decimal ViDo { get; set; }
    public decimal KinhDo { get; set; }
    public DateTime ThoiGianCapNhat { get; set; }
    public double? DoChinhXac { get; set; }

    // Navigation properties
    public GiaoHang GiaoHang { get; set; } = null!;
}
