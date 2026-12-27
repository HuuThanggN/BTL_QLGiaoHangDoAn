using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IAdminReportRepository
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<RevenueReportDto> GetRevenueReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string groupBy,
        CancellationToken cancellationToken = default);

    Task<OrderReportDto> GetOrderReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<RestaurantReportItemDto> Items, int TotalCount)> GetRestaurantReportPagedAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CompletedOrderReportDto> GetCompletedOrdersReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string? paymentMethod,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderReportRowDto>> GetOrdersForExportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetAuditLogsPagedAsync(
        AuditLogQueryParameters query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetDataVersionsPagedAsync(
        DataVersionQueryParameters query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetRecordTimelinePagedAsync(
        string bangDuLieu,
        string khoaBanGhi,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task AddAuditLogAsync(NhatKyHeThong log, CancellationToken cancellationToken = default);
}
