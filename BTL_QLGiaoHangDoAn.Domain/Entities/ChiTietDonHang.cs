namespace BTL_QLGiaoHangDoAn.Domain.Entities;

public class ChiTietDonHang
{
    public int ChiTietDonHangId { get; set; }
    public int DonHangId { get; set; }
    public int MonAnId { get; set; }
    public string TenMonAn { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public decimal ThanhTien { get; set; }

    // Navigation properties
    public DonHang DonHang { get; set; } = null!;
    public MonAn MonAn { get; set; } = null!;
}
