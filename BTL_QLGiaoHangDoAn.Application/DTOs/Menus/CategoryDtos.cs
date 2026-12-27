using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Menus;

public class CategoryDto
{
    public int DanhMucMonAnId { get; set; }
    public int NhaHangId { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
}

public class CategoryQueryParameters
{
    public string? Keyword { get; set; }
    public int? NhaHangId { get; set; }
    public bool? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class CreateCategoryRequest
{
    // Chỉ Admin sử dụng trường này; Restaurant luôn dùng nhà hàng của chính mình.
    public int? NhaHangId { get; set; }

    [Required(ErrorMessage = "Tên danh mục không được để trống.")]
    [MaxLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
    public string TenDanhMuc { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateCategoryRequest
{
    [Required(ErrorMessage = "Tên danh mục không được để trống.")]
    [MaxLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
    public string TenDanhMuc { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;
}
