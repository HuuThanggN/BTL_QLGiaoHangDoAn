using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IInvoiceRepository
{
    Task<(IReadOnlyList<HoaDon> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        string? paymentMethod,
        string? status,
        int? donHangId,
        int? customerUserId,
        int? nhaHangId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<HoaDon?> GetByIdWithDetailsAsync(int hoaDonId, CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ConfirmCodInTransactionAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> InitiateOnlinePaymentInTransactionAsync(
        int hoaDonId,
        int customerUserId,
        Func<int, string> transactionCodeFactory,
        CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ApplySimulatedPaymentResultInTransactionAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string maGiaoDich,
        bool isSuccess,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> RequestRefundInTransactionAsync(
        int hoaDonId,
        int adminUserId,
        string? lyDo,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ApplySimulatedRefundResultInTransactionAsync(
        int hoaDonId,
        int adminUserId,
        bool isSuccess,
        string? ghiChu,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
