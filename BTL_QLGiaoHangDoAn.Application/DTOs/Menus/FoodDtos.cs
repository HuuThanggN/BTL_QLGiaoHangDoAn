using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Menus;

public class FoodDto
{
    public int MonAnId { get; set; }
    public int ThucDonId { get; set; }
    public int DanhMucMonAnId { get; set; }
    public int NhaHangId { get; set; }
    public string TenMonAn { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public decimal DonGia { get; set; }
    public string? AnhMonAn { get; set; }
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}

public class FoodQueryParameters
{
    public string? Keyword { get; set; }
    public int? NhaHangId { get; set; }
    public int? ThucDonId { get; set; }
    public int? DanhMucMonAnId { get; set; }
    public bool? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class CreateFoodRequest
{
    [Required(ErrorMessage = "ThucDonId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "ThucDonId không hợp lệ.")]
    public int ThucDonId { get; set; }

    [Required(ErrorMessage = "DanhMucMonAnId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "DanhMucMonAnId không hợp lệ.")]
    public int DanhMucMonAnId { get; set; }

    [Required(ErrorMessage = "Tên món ăn không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên món ăn tối đa 150 ký tự.")]
    public string TenMonAn { get; set; } = string.Empty;

    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Đơn giá không được để trống.")]
    public decimal DonGia { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn ảnh món ăn tối đa 500 ký tự.")]
    public string? AnhMonAn { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateFoodRequest
{
    [Required(ErrorMessage = "ThucDonId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "ThucDonId không hợp lệ.")]
    public int ThucDonId { get; set; }

    [Required(ErrorMessage = "DanhMucMonAnId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "DanhMucMonAnId không hợp lệ.")]
    public int DanhMucMonAnId { get; set; }

    [Required(ErrorMessage = "Tên món ăn không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên món ăn tối đa 150 ký tự.")]
    public string TenMonAn { get; set; } = string.Empty;

    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Đơn giá không được để trống.")]
    public decimal DonGia { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn ảnh món ăn tối đa 500 ký tự.")]
    public string? AnhMonAn { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateFoodStatusRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public bool? TrangThai { get; set; }
}
