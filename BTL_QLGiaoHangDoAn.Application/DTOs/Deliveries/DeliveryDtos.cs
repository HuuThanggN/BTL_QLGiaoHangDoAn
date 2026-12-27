using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Deliveries;

public class DeliveryQueryParameters
{
    public string? Status { get; set; }
    public int? DonHangId { get; set; }
    public int? NguoiGiaoHangId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AssignShipperRequest
{
    public int? NguoiGiaoHangId { get; set; }
    public int? NguoiDungId { get; set; }
}

public class RejectDeliveryRequest
{
    [Required(ErrorMessage = "Lý do từ chối không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string LyDoTuChoi { get; set; } = string.Empty;
}

public class FailDeliveryRequest
{
    [Required(ErrorMessage = "Lý do giao hàng thất bại không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do thất bại tối đa 500 ký tự.")]
    public string LyDoThatBai { get; set; } = string.Empty;
}

public class AddDeliveryLocationRequest
{
    [Required(ErrorMessage = "Vĩ độ không được để trống.")]
    [Range(-90.0, 90.0, ErrorMessage = "Vĩ độ phải nằm trong khoảng từ -90 đến 90.")]
    public decimal ViDo { get; set; }

    [Required(ErrorMessage = "Kinh độ không được để trống.")]
    [Range(-180.0, 180.0, ErrorMessage = "Kinh độ phải nằm trong khoảng từ -180 đến 180.")]
    public decimal KinhDo { get; set; }

    [Range(0.0, double.MaxValue, ErrorMessage = "Độ chính xác không được âm.")]
    public double? DoChinhXac { get; set; }
}

public class DeliveryLocationDto
{
    public int LichSuViTriGiaoHangId { get; set; }
    public int GiaoHangId { get; set; }
    public decimal ViDo { get; set; }
    public decimal KinhDo { get; set; }
    public DateTime ThoiGianCapNhat { get; set; }
    public double? DoChinhXac { get; set; }
}

public class DeliveryDto
{
    public int GiaoHangId { get; set; }
    public int DonHangId { get; set; }
    public int? NguoiGiaoHangId { get; set; }
    public string? TenNguoiGiaoHang { get; set; }
    public string? BienSoXe { get; set; }
    public string TrangThaiGiaoHang { get; set; } = string.Empty;
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public string? DiaChiGiaoHang { get; set; }
    public string? TenNguoiNhan { get; set; }
    public string? SoDienThoaiNhan { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? LyDoThatBai { get; set; }
    public DateTime? ThoiGianPhanCong { get; set; }
    public DateTime? ThoiGianChapNhan { get; set; }
    public DateTime? ThoiGianLayHang { get; set; }
    public DateTime? ThoiGianGiaoThanhCong { get; set; }
}
