using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Users;

public class AdminUpdateUserRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    public string? SoDienThoai { get; set; }

    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string? DiaChi { get; set; }

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    [MaxLength(20, ErrorMessage = "Vai trò tối đa 20 ký tự.")]
    public string VaiTro { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Đường dẫn ảnh đại diện tối đa 500 ký tự.")]
    public string? AnhDaiDien { get; set; }
}
