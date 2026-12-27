using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Menus;

public class MenuDto
{
    public int ThucDonId { get; set; }
    public int NhaHangId { get; set; }
    public string TenThucDon { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}

public class MenuQueryParameters
{
    public string? Keyword { get; set; }
    public int? NhaHangId { get; set; }
    public bool? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class CreateMenuRequest
{
    // Chỉ Admin sử dụng trường này; Restaurant luôn dùng nhà hàng của chính mình.
    public int? NhaHangId { get; set; }

    [Required(ErrorMessage = "Tên thực đơn không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên thực đơn tối đa 150 ký tự.")]
    public string TenThucDon { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateMenuRequest
{
    [Required(ErrorMessage = "Tên thực đơn không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên thực đơn tối đa 150 ký tự.")]
    public string TenThucDon { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;
}
