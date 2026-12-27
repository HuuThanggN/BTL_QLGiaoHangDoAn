using System.Text.Json;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Admin;

public class DashboardDto
{
    public int TongNguoiDung { get; set; }
    public int TongNhaHang { get; set; }
    public int TongShipper { get; set; }
    public int TongDonHang { get; set; }
    public int DonChoXuLy { get; set; }
    public int DonDangChuanBi { get; set; }
    public int DonDangGiao { get; set; }
    public int DonHoanThanh { get; set; }
    public int DonDaHuy { get; set; }
    public decimal TongDoanhThu { get; set; }
    public decimal DoanhThuCOD { get; set; }
    public decimal DoanhThuOnline { get; set; }
    public decimal DoanhThuHomNay { get; set; }
    public decimal DoanhThuThangNay { get; set; }
}

public class ReportFilterParameters
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? NhaHangId { get; set; }
    public string? Status { get; set; }
    public string? PaymentMethod { get; set; }
    public string GroupBy { get; set; } = "day";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ExportReportParameters
{
    public string Type { get; set; } = "revenue"; // revenue | orders
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? NhaHangId { get; set; }
}

public class RevenuePeriodItemDto
{
    public string KyThongKe { get; set; } = string.Empty;
    public int SoHoaDonHopLe { get; set; }
    public decimal DoanhThuCOD { get; set; }
    public decimal DoanhThuOnline { get; set; }
    public decimal TongDoanhThu { get; set; }
}

public class RevenueReportDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public int TongHoaDonHopLe { get; set; }
    public int SoHoaDonHoanTien { get; set; }
    public decimal DoanhThuCOD { get; set; }
    public decimal DoanhThuOnline { get; set; }
    public decimal TongDoanhThu { get; set; }
    public List<RevenuePeriodItemDto> ChiTietTheoKy { get; set; } = new();
}

public class OrderStatusCountDto
{
    public string TrangThai { get; set; } = string.Empty;
    public int SoLuong { get; set; }
}

public class OrderReportRowDto
{
    public int DonHangId { get; set; }
    public string TenNhaHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public DateTime NgayDat { get; set; }
}

public class OrderReportDto
{
    public int TongDonHang { get; set; }
    public List<OrderStatusCountDto> ThongKeTrangThai { get; set; } = new();
    public List<OrderReportRowDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

public class RestaurantReportItemDto
{
    public int NhaHangId { get; set; }
    public string TenNhaHang { get; set; } = string.Empty;
    public int TongDonHang { get; set; }
    public int DonHoanThanh { get; set; }
    public int DonDaHuy { get; set; }
    public decimal DoanhThuCOD { get; set; }
    public decimal DoanhThuOnline { get; set; }
    public decimal TongDoanhThu { get; set; }
}

public class CompletedOrderReportDto
{
    public int TongDonHoanThanh { get; set; }
    public decimal TongDoanhThuHopLe { get; set; }
    public List<OrderReportRowDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

public class AuditLogQueryParameters
{
    public int? NguoiDungId { get; set; }
    public string? HanhDong { get; set; }
    public string? BangDuLieu { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AuditLogDto
{
    public int NhatKyHeThongId { get; set; }
    public int? NguoiDungId { get; set; }
    public string? EmailNguoiThucHien { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string? BangDuLieu { get; set; }
    public string? KhoaBanGhi { get; set; }
    public string? MoTa { get; set; }
    public string? DiaChiIP { get; set; }
    public DateTime ThoiGian { get; set; }
}

public class DataVersionQueryParameters
{
    public string? BangDuLieu { get; set; }
    public string? KhoaBanGhi { get; set; }
    public int? NguoiDungId { get; set; }
    public string? HanhDong { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class DataVersionDto
{
    public int NhatKyHeThongId { get; set; }
    public int? VersionNumber { get; set; }
    public int? NguoiDungId { get; set; }
    public string? EmailNguoiThucHien { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string? BangDuLieu { get; set; }
    public string? KhoaBanGhi { get; set; }
    public bool IsVersioned { get; set; }
    public string? MoTaTomTat { get; set; }
    public JsonElement? OldValue { get; set; }
    public JsonElement? NewValue { get; set; }
    public string? DiaChiIP { get; set; }
    public DateTime ThoiGian { get; set; }
}

public class ExportFileResult
{
    public byte[] Content { get; init; } = Array.Empty<byte>();
    public string ContentType { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
}
