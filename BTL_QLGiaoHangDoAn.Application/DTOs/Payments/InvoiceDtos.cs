using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Payments;

public class InvoiceQueryParameters
{
    public string? Keyword { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Status { get; set; }
    public int? DonHangId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class InitiatePaymentRequest
{
    // Bắt mọi trường ngoài ý muốn để từ chối nếu Client cố gửi giả mạo TrangThaiThanhToan / TongTien / MaGiaoDich.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtraFields { get; set; }
}

public class SimulatePaymentResultRequest
{
    [Required(ErrorMessage = "Trạng thái kết quả mô phỏng không được để trống.")]
    public bool? IsSuccess { get; set; }

    [Required(ErrorMessage = "Mã giao dịch không được để trống.")]
    [MaxLength(100, ErrorMessage = "Mã giao dịch tối đa 100 ký tự.")]
    public string MaGiaoDich { get; set; } = string.Empty;
}

public class RefundInvoiceRequest
{
    [MaxLength(500, ErrorMessage = "Lý do hoàn tiền tối đa 500 ký tự.")]
    public string? LyDo { get; set; }
}

public class SimulateRefundResultRequest
{
    [Required(ErrorMessage = "Trạng thái kết quả mô phỏng không được để trống.")]
    public bool? IsSuccess { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class InvoiceDto
{
    public int HoaDonId { get; set; }
    public int DonHangId { get; set; }
    public int NguoiDungId { get; set; }
    public int NhaHangId { get; set; }
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = string.Empty;
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public string? MaGiaoDich { get; set; }
    public DateTime? NgayThanhToan { get; set; }
    public DateTime? NgayHoanTien { get; set; }
}

public class InitiatePaymentResponse
{
    public int HoaDonId { get; set; }
    public int DonHangId { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThaiThanhToan { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string PaymentUrl { get; set; } = string.Empty;
}
