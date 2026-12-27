using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IReportExportService
{
    ExportFileResult ExportRevenueCsv(RevenueReportDto report);
    ExportFileResult ExportRevenueExcel(RevenueReportDto report);
    ExportFileResult ExportRevenuePdf(RevenueReportDto report);

    ExportFileResult ExportOrdersCsv(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate);
    ExportFileResult ExportOrdersExcel(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate);
    ExportFileResult ExportOrdersPdf(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate);
}
