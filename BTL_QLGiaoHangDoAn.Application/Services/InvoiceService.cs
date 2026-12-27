using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Payments;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class InvoiceService : IInvoiceService
{
    private static readonly string[] ForbiddenClientFields =
    [
        "trangThaiThanhToan", "ngayThanhToan", "ngayHoanTien", "maGiaoDich", "tongTien"
    ];

    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService? _auditLogService;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IRestaurantRepository restaurantRepository,
        IPaymentGatewayService paymentGatewayService,
        INotificationService notificationService,
        IAuditLogService? auditLogService = null)
    {
        _invoiceRepository = invoiceRepository;
        _restaurantRepository = restaurantRepository;
        _paymentGatewayService = paymentGatewayService;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<ServiceResult<PagedResult<InvoiceDto>>> GetMyInvoicesAsync(
        InvoiceQueryParameters query,
        int customerUserId,
        CancellationToken cancellationToken = default)
    {
        var methodFilter = NormalizePaymentMethod(query.PaymentMethod);
        if (methodFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Phương thức thanh toán lọc không hợp lệ (chỉ chấp nhận COD hoặc Online).", 400);
        }

        var statusFilter = NormalizePaymentStatus(query.Status);
        if (statusFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Trạng thái thanh toán lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _invoiceRepository.GetPagedAsync(
            query.Keyword?.Trim(), methodFilter.Value, statusFilter.Value, query.DonHangId,
            customerUserId, null, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<InvoiceDto>>.Ok(new PagedResult<InvoiceDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách hóa đơn của bạn thành công.");
    }

    public async Task<ServiceResult<PagedResult<InvoiceDto>>> GetRestaurantInvoicesAsync(
        InvoiceQueryParameters query,
        int restaurantUserId,
        CancellationToken cancellationToken = default)
    {
        var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(restaurantUserId, cancellationToken);
        if (myRestaurant is null)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
        }

        var methodFilter = NormalizePaymentMethod(query.PaymentMethod);
        if (methodFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Phương thức thanh toán lọc không hợp lệ.", 400);
        }

        var statusFilter = NormalizePaymentStatus(query.Status);
        if (statusFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Trạng thái thanh toán lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _invoiceRepository.GetPagedAsync(
            query.Keyword?.Trim(), methodFilter.Value, statusFilter.Value, query.DonHangId,
            null, myRestaurant.NhaHangId, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<InvoiceDto>>.Ok(new PagedResult<InvoiceDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách hóa đơn nhà hàng thành công.");
    }

    public async Task<ServiceResult<PagedResult<InvoiceDto>>> GetAllInvoicesAsync(
        InvoiceQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var methodFilter = NormalizePaymentMethod(query.PaymentMethod);
        if (methodFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Phương thức thanh toán lọc không hợp lệ.", 400);
        }

        var statusFilter = NormalizePaymentStatus(query.Status);
        if (statusFilter.Invalid)
        {
            return ServiceResult<PagedResult<InvoiceDto>>.Fail("Trạng thái thanh toán lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _invoiceRepository.GetPagedAsync(
            query.Keyword?.Trim(), methodFilter.Value, statusFilter.Value, query.DonHangId,
            null, null, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<InvoiceDto>>.Ok(new PagedResult<InvoiceDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách toàn bộ hóa đơn thành công.");
    }

    public async Task<ServiceResult<InvoiceDto>> GetInvoiceByIdAsync(
        int hoaDonId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _invoiceRepository.GetByIdWithDetailsAsync(hoaDonId, cancellationToken);
        if (invoice is null)
        {
            return ServiceResult<InvoiceDto>.Fail("Không tìm thấy hóa đơn.", 404);
        }

        if (!CanViewInvoice(invoice, currentUserId, role))
        {
            return ServiceResult<InvoiceDto>.Fail("Bạn không có quyền xem hóa đơn này.", 403);
        }

        return ServiceResult<InvoiceDto>.Ok(MapToDto(invoice), "Lấy chi tiết hóa đơn thành công.");
    }

    public async Task<ServiceResult<InvoiceDto>> ConfirmCodAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var oldInvoice = await _invoiceRepository.GetByIdWithDetailsAsync(hoaDonId, cancellationToken);
        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(oldInvoice);

        var result = await _invoiceRepository.ConfirmCodInTransactionAsync(
            hoaDonId, actorUserId, isAdmin, ipAddress, cancellationToken);

        if (!result.Success || result.Invoice is null)
        {
            return ServiceResult<InvoiceDto>.Fail(result.Message, result.StatusCode);
        }

        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                actorUserId, "XAC_NHAN_THANH_TOAN_COD", "HoaDon", result.Invoice.HoaDonId.ToString(),
                $"Xác nhận thu tiền COD hóa đơn #{result.Invoice.HoaDonId}.", oldSnapshot, result.Invoice, ipAddress, cancellationToken);
        }

        await _notificationService.EnqueueNotificationAsync(
            result.Invoice.DonHang.NguoiDungId,
            $"Xác nhận thanh toán COD đơn #{result.Invoice.DonHangId}",
            $"Hóa đơn #{result.Invoice.HoaDonId} ({result.Invoice.TongTien:N0} VNĐ) đã được xác nhận thu tiền COD thành công.",
            "PAYMENT_COD_CONFIRMED",
            cancellationToken);

        return ServiceResult<InvoiceDto>.Ok(MapToDto(result.Invoice), result.Message);
    }

    public async Task<ServiceResult<InitiatePaymentResponse>> InitiateOnlinePaymentAsync(
        int hoaDonId,
        InitiatePaymentRequest? request,
        int customerUserId,
        CancellationToken cancellationToken = default)
    {
        if (request?.ExtraFields is not null && request.ExtraFields.Keys.Any(
            k => ForbiddenClientFields.Contains(k, StringComparer.OrdinalIgnoreCase)))
        {
            return ServiceResult<InitiatePaymentResponse>.Fail(
                "Không được phép gửi trực tiếp trạng thái thanh toán hoặc thông tin tài chính từ Client.",
                400);
        }

        var result = await _invoiceRepository.InitiateOnlinePaymentInTransactionAsync(
            hoaDonId,
            customerUserId,
            id => _paymentGatewayService.GenerateTransactionCode(id),
            cancellationToken);

        if (!result.Success || result.Invoice is null)
        {
            return ServiceResult<InitiatePaymentResponse>.Fail(result.Message, result.StatusCode);
        }

        var invoice = result.Invoice;
        var paymentUrl = _paymentGatewayService.GeneratePaymentUrl(
            invoice.HoaDonId, invoice.TongTien, invoice.MaGiaoDich!);

        return ServiceResult<InitiatePaymentResponse>.Ok(new InitiatePaymentResponse
        {
            HoaDonId = invoice.HoaDonId,
            DonHangId = invoice.DonHangId,
            TongTien = invoice.TongTien,
            TrangThaiThanhToan = invoice.TrangThaiThanhToan,
            MaGiaoDich = invoice.MaGiaoDich!,
            PaymentUrl = paymentUrl
        }, result.Message);
    }

    public async Task<ServiceResult<InvoiceDto>> SimulatePaymentResultAsync(
        int hoaDonId,
        SimulatePaymentResultRequest request,
        int actorUserId,
        bool isAdmin,
        bool isDevelopment,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!isDevelopment)
        {
            return ServiceResult<InvoiceDto>.Fail(
                "Endpoint mô phỏng thanh toán chỉ được phép sử dụng trong môi trường Development.",
                403);
        }

        if (request.IsSuccess is null)
        {
            return ServiceResult<InvoiceDto>.Fail("Trạng thái kết quả mô phỏng không được để trống.", 400);
        }

        var oldInvoice = await _invoiceRepository.GetByIdWithDetailsAsync(hoaDonId, cancellationToken);
        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(oldInvoice);

        var result = await _invoiceRepository.ApplySimulatedPaymentResultInTransactionAsync(
            hoaDonId, actorUserId, isAdmin, request.MaGiaoDich.Trim(), request.IsSuccess.Value, ipAddress, cancellationToken);

        if (!result.Success || result.Invoice is null)
        {
            return ServiceResult<InvoiceDto>.Fail(result.Message, result.StatusCode);
        }

        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                actorUserId, "CAP_NHAT_THANH_TOAN_ONLINE", "HoaDon", result.Invoice.HoaDonId.ToString(),
                $"Cập nhật kết quả thanh toán Online hóa đơn #{result.Invoice.HoaDonId} -> {result.Invoice.TrangThaiThanhToan}.",
                oldSnapshot, result.Invoice, ipAddress, cancellationToken);
        }

        var paidOk = result.Invoice.TrangThaiThanhToan == PaymentStatuses.Paid;
        await _notificationService.EnqueueNotificationAsync(
            result.Invoice.DonHang.NguoiDungId,
            paidOk
                ? $"Thanh toán Online thành công đơn #{result.Invoice.DonHangId}"
                : $"Thanh toán Online thất bại đơn #{result.Invoice.DonHangId}",
            paidOk
                ? $"Hóa đơn #{result.Invoice.HoaDonId} ({result.Invoice.TongTien:N0} VNĐ) đã được thanh toán thành công."
                : $"Giao dịch thanh toán Online cho hóa đơn #{result.Invoice.HoaDonId} không thành công. Bạn có thể thử lại.",
            paidOk ? "PAYMENT_ONLINE_SUCCEEDED" : "PAYMENT_ONLINE_FAILED",
            cancellationToken);

        return ServiceResult<InvoiceDto>.Ok(MapToDto(result.Invoice), result.Message);
    }

    public async Task<ServiceResult<InvoiceDto>> RequestRefundAsync(
        int hoaDonId,
        RefundInvoiceRequest? request,
        int adminUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var oldInvoice = await _invoiceRepository.GetByIdWithDetailsAsync(hoaDonId, cancellationToken);
        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(oldInvoice);

        var result = await _invoiceRepository.RequestRefundInTransactionAsync(
            hoaDonId, adminUserId, request?.LyDo?.Trim(), ipAddress, cancellationToken);

        if (!result.Success || result.Invoice is null)
        {
            return ServiceResult<InvoiceDto>.Fail(result.Message, result.StatusCode);
        }

        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                adminUserId, "YEU_CAU_HOAN_TIEN", "HoaDon", result.Invoice.HoaDonId.ToString(),
                $"Admin yêu cầu hoàn tiền hóa đơn #{result.Invoice.HoaDonId}.", oldSnapshot, result.Invoice, ipAddress, cancellationToken);
        }

        await _notificationService.EnqueueNotificationAsync(
            result.Invoice.DonHang.NguoiDungId,
            $"Yêu cầu hoàn tiền hóa đơn #{result.Invoice.HoaDonId}",
            $"Hóa đơn #{result.Invoice.HoaDonId} cho đơn hàng #{result.Invoice.DonHangId} đang được xử lý hoàn tiền.",
            "REFUND_REQUESTED",
            cancellationToken);

        return ServiceResult<InvoiceDto>.Ok(MapToDto(result.Invoice), result.Message);
    }

    public async Task<ServiceResult<InvoiceDto>> SimulateRefundResultAsync(
        int hoaDonId,
        SimulateRefundResultRequest request,
        int adminUserId,
        bool isDevelopment,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!isDevelopment)
        {
            return ServiceResult<InvoiceDto>.Fail(
                "Endpoint mô phỏng hoàn tiền chỉ được phép sử dụng trong môi trường Development.",
                403);
        }

        if (request.IsSuccess is null)
        {
            return ServiceResult<InvoiceDto>.Fail("Trạng thái kết quả mô phỏng không được để trống.", 400);
        }

        var oldInvoice = await _invoiceRepository.GetByIdWithDetailsAsync(hoaDonId, cancellationToken);
        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(oldInvoice);

        var result = await _invoiceRepository.ApplySimulatedRefundResultInTransactionAsync(
            hoaDonId, adminUserId, request.IsSuccess.Value, request.GhiChu?.Trim(), ipAddress, cancellationToken);

        if (!result.Success || result.Invoice is null)
        {
            return ServiceResult<InvoiceDto>.Fail(result.Message, result.StatusCode);
        }

        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                adminUserId, "CAP_NHAT_HOAN_TIEN", "HoaDon", result.Invoice.HoaDonId.ToString(),
                $"Cập nhật kết quả hoàn tiền hóa đơn #{result.Invoice.HoaDonId} -> {result.Invoice.TrangThaiThanhToan}.",
                oldSnapshot, result.Invoice, ipAddress, cancellationToken);
        }

        var refundedOk = result.Invoice.TrangThaiThanhToan == PaymentStatuses.Refunded;
        await _notificationService.EnqueueNotificationAsync(
            result.Invoice.DonHang.NguoiDungId,
            refundedOk
                ? $"Hoàn tiền thành công hóa đơn #{result.Invoice.HoaDonId}"
                : $"Hoàn tiền chưa thành công hóa đơn #{result.Invoice.HoaDonId}",
            refundedOk
                ? $"Hóa đơn #{result.Invoice.HoaDonId} ({result.Invoice.TongTien:N0} VNĐ) đã được hoàn tiền thành công."
                : $"Quá trình hoàn tiền cho hóa đơn #{result.Invoice.HoaDonId} gặp sự cố và đang chờ xử lý lại.",
            refundedOk ? "REFUND_SUCCEEDED" : "REFUND_FAILED",
            cancellationToken);

        return ServiceResult<InvoiceDto>.Ok(MapToDto(result.Invoice), result.Message);
    }

    private static bool CanViewInvoice(HoaDon invoice, int currentUserId, string? role)
    {
        if (string.Equals(role, AppRoles.Admin, StringComparison.Ordinal))
        {
            return true;
        }

        if (string.Equals(role, AppRoles.Customer, StringComparison.Ordinal))
        {
            return invoice.DonHang is not null && invoice.DonHang.NguoiDungId == currentUserId;
        }

        if (string.Equals(role, AppRoles.Restaurant, StringComparison.Ordinal))
        {
            return invoice.DonHang?.NhaHang is not null && invoice.DonHang.NhaHang.NguoiDungId == currentUserId;
        }

        return false;
    }

    private static (bool Invalid, string? Value) NormalizePaymentMethod(string? method)
    {
        if (string.IsNullOrWhiteSpace(method)) return (false, null);
        var match = PaymentMethods.All.FirstOrDefault(
            m => string.Equals(m, method.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is null ? (true, null) : (false, match);
    }

    private static (bool Invalid, string? Value) NormalizePaymentStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return (false, null);
        var match = PaymentStatuses.All.FirstOrDefault(
            s => string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is null ? (true, null) : (false, match);
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize switch { < 1 => 10, > 100 => 100, _ => pageSize };
        return (p, ps);
    }

    private static InvoiceDto MapToDto(HoaDon entity) => new()
    {
        HoaDonId = entity.HoaDonId,
        DonHangId = entity.DonHangId,
        NguoiDungId = entity.DonHang?.NguoiDungId ?? 0,
        NhaHangId = entity.DonHang?.NhaHangId ?? 0,
        PhuongThucThanhToan = entity.PhuongThucThanhToan,
        TrangThaiThanhToan = entity.TrangThaiThanhToan,
        TrangThaiDonHang = entity.DonHang?.TrangThaiDonHang ?? string.Empty,
        TongTien = entity.TongTien,
        MaGiaoDich = entity.MaGiaoDich,
        NgayThanhToan = entity.NgayThanhToan,
        NgayHoanTien = entity.NgayHoanTien
    };
}
