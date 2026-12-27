using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;

public class CreateRestaurantRequest
{
    [Required(ErrorMessage = "NguoiDungId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "NguoiDungId không hợp lệ.")]
    public int NguoiDungId { get; set; }

    [Required(ErrorMessage = "Tên nhà hàng không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên nhà hàng tối đa 150 ký tự.")]
    public string TenNhaHang { get; set; } = string.Empty;

    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Địa chỉ không được để trống.")]
    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string DiaChi { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    public string? SoDienThoai { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn ảnh đại diện tối đa 500 ký tự.")]
    public string? AnhDaiDien { get; set; }

    public TimeOnly? GioMoCua { get; set; }
    public TimeOnly? GioDongCua { get; set; }
    public bool TrangThai { get; set; } = true;
}
