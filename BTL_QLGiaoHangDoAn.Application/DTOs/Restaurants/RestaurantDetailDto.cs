namespace BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;

public class RestaurantDetailDto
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
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}
