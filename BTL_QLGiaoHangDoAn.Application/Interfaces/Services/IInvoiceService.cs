using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Payments;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IInvoiceService
{
    Task<ServiceResult<PagedResult<InvoiceDto>>> GetMyInvoicesAsync(
        InvoiceQueryParameters query,
        int customerUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<InvoiceDto>>> GetRestaurantInvoicesAsync(
        InvoiceQueryParameters query,
        int restaurantUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<InvoiceDto>>> GetAllInvoicesAsync(
        InvoiceQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> GetInvoiceByIdAsync(
        int hoaDonId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> ConfirmCodAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InitiatePaymentResponse>> InitiateOnlinePaymentAsync(
        int hoaDonId,
        InitiatePaymentRequest? request,
        int customerUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> SimulatePaymentResultAsync(
        int hoaDonId,
        SimulatePaymentResultRequest request,
        int actorUserId,
        bool isAdmin,
        bool isDevelopment,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> RequestRefundAsync(
        int hoaDonId,
        RefundInvoiceRequest? request,
        int adminUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> SimulateRefundResultAsync(
        int hoaDonId,
        SimulateRefundResultRequest request,
        int adminUserId,
        bool isDevelopment,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
