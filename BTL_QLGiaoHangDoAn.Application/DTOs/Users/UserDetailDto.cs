namespace BTL_QLGiaoHangDoAn.Application.DTOs.Users;

public class UserDetailDto
{
    public int NguoiDungId { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public string? AnhDaiDien { get; set; }
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}
