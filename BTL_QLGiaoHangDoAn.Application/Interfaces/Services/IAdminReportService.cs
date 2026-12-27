using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IAdminReportService
{
    Task<ServiceResult<DashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<RevenueReportDto>> GetRevenueReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderReportDto>> GetOrderReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<RestaurantReportItemDto>>> GetRestaurantReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<CompletedOrderReportDto>> GetCompletedOrdersReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ExportFileResult>> ExportReportAsync(
        string format,
        ExportReportParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<AuditLogDto>>> GetAuditLogsAsync(
        AuditLogQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<DataVersionDto>>> GetDataVersionsAsync(
        DataVersionQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<DataVersionDto>>> GetRecordTimelineAsync(
        string bangDuLieu,
        string khoaBanGhi,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
}
