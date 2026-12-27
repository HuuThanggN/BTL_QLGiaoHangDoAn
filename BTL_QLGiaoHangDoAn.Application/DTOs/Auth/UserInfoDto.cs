namespace BTL_QLGiaoHangDoAn.Application.DTOs.Auth;

public class UserInfoDto
{
    public int NguoiDungId { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public bool TrangThai { get; set; }
}
