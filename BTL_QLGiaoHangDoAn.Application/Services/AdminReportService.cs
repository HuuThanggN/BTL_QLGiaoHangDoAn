using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class AdminReportService : IAdminReportService
{
    private static readonly string[] ValidOrderStatuses =
    [
        OrderStatuses.Pending, OrderStatuses.Confirmed, OrderStatuses.Preparing,
        OrderStatuses.ReadyForPickup, OrderStatuses.Delivering, OrderStatuses.Completed, OrderStatuses.Cancelled
    ];

    private readonly IAdminReportRepository _repository;
    private readonly IReportExportService _exportService;
    private readonly ICacheService _cacheService;

    public AdminReportService(
        IAdminReportRepository repository,
        IReportExportService exportService,
        ICacheService cacheService)
    {
        _repository = repository;
        _exportService = exportService;
        _cacheService = cacheService;
    }

    public async Task<ServiceResult<DashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        const string cacheKey = $"{CachePrefixes.Dashboard}summary";
        var cached = await _cacheService.GetAsync<DashboardDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return ServiceResult<DashboardDto>.Ok(cached, "Lấy thống kê Dashboard thành công.");
        }

        var dashboard = await _repository.GetDashboardAsync(cancellationToken);
        await _cacheService.SetAsync(
            cacheKey,
            dashboard,
            TimeSpan.FromSeconds(60),
            CachePrefixes.Dashboard,
            cancellationToken);

        return ServiceResult<DashboardDto>.Ok(dashboard, "Lấy thống kê Dashboard thành công.");
    }

    public async Task<ServiceResult<RevenueReportDto>> GetRevenueReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<RevenueReportDto>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        var groupBy = string.Equals(query.GroupBy?.Trim(), "month", StringComparison.OrdinalIgnoreCase)
            ? "month"
            : "day";

        var report = await _repository.GetRevenueReportAsync(
            query.FromDate, query.ToDate, query.NhaHangId, groupBy, cancellationToken);

        return ServiceResult<RevenueReportDto>.Ok(report, "Lấy báo cáo doanh thu thành công.");
    }

    public async Task<ServiceResult<OrderReportDto>> GetOrderReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<OrderReportDto>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            normalizedStatus = ValidOrderStatuses.FirstOrDefault(
                s => string.Equals(s, query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            if (normalizedStatus is null)
            {
                return ServiceResult<OrderReportDto>.Fail("Trạng thái đơn hàng lọc không hợp lệ.", 400);
            }
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var report = await _repository.GetOrderReportAsync(
            query.FromDate, query.ToDate, query.NhaHangId, normalizedStatus, page, pageSize, cancellationToken);

        return ServiceResult<OrderReportDto>.Ok(report, "Lấy báo cáo đơn hàng thành công.");
    }

    public async Task<ServiceResult<PagedResult<RestaurantReportItemDto>>> GetRestaurantReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<PagedResult<RestaurantReportItemDto>>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _repository.GetRestaurantReportPagedAsync(
            query.FromDate, query.ToDate, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<RestaurantReportItemDto>>.Ok(new PagedResult<RestaurantReportItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy báo cáo theo nhà hàng thành công.");
    }

    public async Task<ServiceResult<CompletedOrderReportDto>> GetCompletedOrdersReportAsync(
        ReportFilterParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<CompletedOrderReportDto>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        string? normalizedMethod = null;
        if (!string.IsNullOrWhiteSpace(query.PaymentMethod))
        {
            normalizedMethod = PaymentMethods.All.FirstOrDefault(
                m => string.Equals(m, query.PaymentMethod.Trim(), StringComparison.OrdinalIgnoreCase));
            if (normalizedMethod is null)
            {
                return ServiceResult<CompletedOrderReportDto>.Fail("Phương thức thanh toán lọc không hợp lệ (COD/Online).", 400);
            }
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var report = await _repository.GetCompletedOrdersReportAsync(
            query.FromDate, query.ToDate, query.NhaHangId, normalizedMethod, page, pageSize, cancellationToken);

        return ServiceResult<CompletedOrderReportDto>.Ok(report, "Lấy báo cáo đơn hàng hoàn thành thành công.");
    }

    public async Task<ServiceResult<ExportFileResult>> ExportReportAsync(
        string format,
        ExportReportParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<ExportFileResult>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        var type = (query.Type ?? "revenue").Trim().ToLowerInvariant();
        if (type is not ("revenue" or "orders"))
        {
            return ServiceResult<ExportFileResult>.Fail("Loại báo cáo xuất không hợp lệ. Chỉ chấp nhận 'revenue' hoặc 'orders'.", 400);
        }

        var fmt = format.Trim().ToLowerInvariant();
        ExportFileResult file;

        if (type == "revenue")
        {
            var revenueReport = await _repository.GetRevenueReportAsync(
                query.FromDate, query.ToDate, query.NhaHangId, "day", cancellationToken);

            file = fmt switch
            {
                "csv" => _exportService.ExportRevenueCsv(revenueReport),
                "excel" => _exportService.ExportRevenueExcel(revenueReport),
                "pdf" => _exportService.ExportRevenuePdf(revenueReport),
                _ => throw new ArgumentOutOfRangeException(nameof(format))
            };
        }
        else
        {
            var rows = await _repository.GetOrdersForExportAsync(
                query.FromDate, query.ToDate, query.NhaHangId, cancellationToken);

            file = fmt switch
            {
                "csv" => _exportService.ExportOrdersCsv(rows, query.FromDate, query.ToDate),
                "excel" => _exportService.ExportOrdersExcel(rows, query.FromDate, query.ToDate),
                "pdf" => _exportService.ExportOrdersPdf(rows, query.FromDate, query.ToDate),
                _ => throw new ArgumentOutOfRangeException(nameof(format))
            };
        }

        return ServiceResult<ExportFileResult>.Ok(file, "Xuất báo cáo thành công.");
    }

    public async Task<ServiceResult<PagedResult<AuditLogDto>>> GetAuditLogsAsync(
        AuditLogQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<PagedResult<AuditLogDto>>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _repository.GetAuditLogsPagedAsync(query, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<AuditLogDto>>.Ok(new PagedResult<AuditLogDto>
        {
            Items = items.Select(x => new AuditLogDto
            {
                NhatKyHeThongId = x.NhatKyHeThongId,
                NguoiDungId = x.NguoiDungId,
                EmailNguoiThucHien = x.NguoiDung?.Email,
                HanhDong = x.HanhDong,
                BangDuLieu = x.BangDuLieu,
                KhoaBanGhi = x.KhoaBanGhi,
                MoTa = x.MoTa,
                DiaChiIP = x.DiaChiIP,
                ThoiGian = x.ThoiGian
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy nhật ký hệ thống thành công.");
    }

    public async Task<ServiceResult<PagedResult<DataVersionDto>>> GetDataVersionsAsync(
        DataVersionQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
        {
            return ServiceResult<PagedResult<DataVersionDto>>.Fail("FromDate không được lớn hơn ToDate.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _repository.GetDataVersionsPagedAsync(query, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<DataVersionDto>>.Ok(new PagedResult<DataVersionDto>
        {
            Items = items.Select(x => MapToDataVersionDto(x, null)).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy lịch sử phiên bản dữ liệu thành công.");
    }

    public async Task<ServiceResult<PagedResult<DataVersionDto>>> GetRecordTimelineAsync(
        string bangDuLieu,
        string khoaBanGhi,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bangDuLieu) || string.IsNullOrWhiteSpace(khoaBanGhi))
        {
            return ServiceResult<PagedResult<DataVersionDto>>.Fail("Bảng dữ liệu và khóa bản ghi không được để trống.", 400);
        }

        var (p, ps) = NormalizePaging(page, pageSize);
        var (items, totalCount) = await _repository.GetRecordTimelinePagedAsync(bangDuLieu, khoaBanGhi, p, ps, cancellationToken);

        var offset = (p - 1) * ps;
        var mapped = items.Select((x, idx) =>
        {
            var versionNumber = Math.Max(1, totalCount - (offset + idx));
            return MapToDataVersionDto(x, versionNumber);
        }).ToList();

        return ServiceResult<PagedResult<DataVersionDto>>.Ok(new PagedResult<DataVersionDto>
        {
            Items = mapped,
            TotalCount = totalCount,
            Page = p,
            PageSize = ps
        }, "Lấy timeline phiên bản bản ghi thành công.");
    }

    private static DataVersionDto MapToDataVersionDto(BTL_QLGiaoHangDoAn.Domain.Entities.NhatKyHeThong x, int? versionNumber)
    {
        var (isVersioned, summary, oldValue, newValue) = DataVersionSnapshotHelper.ParseVersionPayload(x.MoTa);
        return new DataVersionDto
        {
            NhatKyHeThongId = x.NhatKyHeThongId,
            VersionNumber = versionNumber,
            NguoiDungId = x.NguoiDungId,
            EmailNguoiThucHien = x.NguoiDung?.Email,
            HanhDong = x.HanhDong,
            BangDuLieu = x.BangDuLieu,
            KhoaBanGhi = x.KhoaBanGhi,
            IsVersioned = isVersioned,
            MoTaTomTat = summary,
            OldValue = oldValue,
            NewValue = newValue,
            DiaChiIP = x.DiaChiIP,
            ThoiGian = x.ThoiGian
        };
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize switch { < 1 => 10, > 100 => 100, _ => pageSize };
        return (p, ps);
    }
}
