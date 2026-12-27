using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Orders;

public class CreateOrderItemRequest
{
    [Required(ErrorMessage = "MonAnId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "MonAnId không hợp lệ.")]
    public int MonAnId { get; set; }

    [Required(ErrorMessage = "Số lượng không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    public int SoLuong { get; set; }
}

public class CreateOrderRequest
{
    [Required(ErrorMessage = "NhaHangId không được để trống.")]
    [Range(1, int.MaxValue, ErrorMessage = "NhaHangId không hợp lệ.")]
    public int NhaHangId { get; set; }

    [Required(ErrorMessage = "Địa chỉ giao hàng không được để trống.")]
    [MaxLength(255, ErrorMessage = "Địa chỉ giao hàng tối đa 255 ký tự.")]
    public string DiaChiGiaoHang { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên người nhận không được để trống.")]
    [MaxLength(100, ErrorMessage = "Tên người nhận tối đa 100 ký tự.")]
    public string TenNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại nhận không được để trống.")]
    [MaxLength(15, ErrorMessage = "Số điện thoại nhận tối đa 15 ký tự.")]
    public string SoDienThoaiNhan { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }

    [MaxLength(20, ErrorMessage = "Phương thức thanh toán tối đa 20 ký tự.")]
    public string PhuongThucThanhToan { get; set; } = "COD";

    [Required(ErrorMessage = "Danh sách món ăn không được để trống.")]
    [MinLength(1, ErrorMessage = "Đơn hàng phải có ít nhất 1 món ăn.")]
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class RejectOrderRequest
{
    [MaxLength(450, ErrorMessage = "Lý do từ chối tối đa 450 ký tự.")]
    public string? LyDo { get; set; }
}

public class UpdateOrderStatusRequest
{
    [Required(ErrorMessage = "Trạng thái đơn hàng không được để trống.")]
    [MaxLength(30, ErrorMessage = "Trạng thái đơn hàng tối đa 30 ký tự.")]
    public string TrangThaiDonHang { get; set; } = string.Empty;
}

public class OrderQueryParameters
{
    public string? Status { get; set; }
    public int? NhaHangId { get; set; }
    public int? NguoiDungId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class OrderItemDto
{
    public int ChiTietDonHangId { get; set; }
    public int MonAnId { get; set; }
    public string TenMonAn { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public decimal ThanhTien { get; set; }
}

public class OrderSummaryDto
{
    public int DonHangId { get; set; }
    public int NguoiDungId { get; set; }
    public int NhaHangId { get; set; }
    public string TenNhaHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public decimal TongTienMonAn { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
}

public class OrderDetailDto
{
    public int DonHangId { get; set; }
    public int NguoiDungId { get; set; }
    public int NhaHangId { get; set; }
    public string TenNhaHang { get; set; } = string.Empty;
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    public decimal TongTienMonAn { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public DateTime NgayDat { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}
