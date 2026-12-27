namespace BTL_QLGiaoHangDoAn.Application.DTOs.Shippers;

public class ShipperQueryParameters
{
    public string? Keyword { get; set; }
    public bool? TrangThaiHoatDong { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ShipperDto
{
    public int NguoiGiaoHangId { get; set; }
    public int NguoiDungId { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? BienSoXe { get; set; }
    public string? LoaiPhuongTien { get; set; }
    public bool TrangThaiHoatDong { get; set; }
    public bool TrangThaiTaiKhoan { get; set; }
    public DateTime NgayTao { get; set; }
}
