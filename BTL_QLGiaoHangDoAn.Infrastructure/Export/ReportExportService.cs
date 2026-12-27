using System.Text;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Export;

public class ReportExportService : IReportExportService
{
    static ReportExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    #region Revenue Exports

    public ExportFileResult ExportRevenueCsv(RevenueReportDto report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO DOANH THU HỆ THỐNG GIAO HÀNG ĐỒ ĂN");
        sb.AppendLine($"Từ ngày,{FormatDate(report.FromDate)},Đến ngày,{FormatDate(report.ToDate)}");
        sb.AppendLine();
        sb.AppendLine("Kỳ thống kê,Số hóa đơn hợp lệ,Doanh thu COD (VNĐ),Doanh thu Online (VNĐ),Tổng doanh thu (VNĐ)");

        foreach (var item in report.ChiTietTheoKy)
        {
            sb.AppendLine($"{EscapeCsv(item.KyThongKe)},{item.SoHoaDonHopLe},{item.DoanhThuCOD:0.00},{item.DoanhThuOnline:0.00},{item.TongDoanhThu:0.00}");
        }

        sb.AppendLine();
        sb.AppendLine($"TỔNG CỘNG,{report.TongHoaDonHopLe},{report.DoanhThuCOD:0.00},{report.DoanhThuOnline:0.00},{report.TongDoanhThu:0.00}");
        sb.AppendLine($"Số hóa đơn hoàn tiền (không tính doanh thu),{report.SoHoaDonHoanTien}");

        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var bytes = bom.Concat(body).ToArray();

        return new ExportFileResult
        {
            Content = bytes,
            ContentType = "text/csv; charset=utf-8",
            FileName = $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv"
        };
    }

    public ExportFileResult ExportRevenueExcel(RevenueReportDto report)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Báo cáo doanh thu");

        ws.Cell(1, 1).Value = "BÁO CÁO DOANH THU HỆ THỐNG GIAO HÀNG ĐỒ ĂN";
        ws.Range(1, 1, 1, 5).Merge().Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Khoảng thời gian: {FormatDate(report.FromDate)} - {FormatDate(report.ToDate)}";
        ws.Range(2, 1, 2, 5).Merge();

        var headers = new[] { "Kỳ thống kê", "Số hóa đơn hợp lệ", "Doanh thu COD (VNĐ)", "Doanh thu Online (VNĐ)", "Tổng doanh thu (VNĐ)" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(4, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.LightGray);
        }

        int row = 5;
        foreach (var item in report.ChiTietTheoKy)
        {
            ws.Cell(row, 1).Value = item.KyThongKe;
            ws.Cell(row, 2).Value = item.SoHoaDonHopLe;
            ws.Cell(row, 3).Value = item.DoanhThuCOD;
            ws.Cell(row, 4).Value = item.DoanhThuOnline;
            ws.Cell(row, 5).Value = item.TongDoanhThu;
            ws.Range(row, 3, row, 5).Style.NumberFormat.Format = "#,##0";
            row++;
        }

        ws.Cell(row, 1).Value = "TỔNG CỘNG";
        ws.Cell(row, 2).Value = report.TongHoaDonHopLe;
        ws.Cell(row, 3).Value = report.DoanhThuCOD;
        ws.Cell(row, 4).Value = report.DoanhThuOnline;
        ws.Cell(row, 5).Value = report.TongDoanhThu;
        ws.Range(row, 1, row, 5).Style.Font.SetBold();
        ws.Range(row, 3, row, 5).Style.NumberFormat.Format = "#,##0";

        ws.Cell(row + 1, 1).Value = $"Số hóa đơn hoàn tiền (loại trừ): {report.SoHoaDonHoanTien}";
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return new ExportFileResult
        {
            Content = stream.ToArray(),
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            FileName = $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx"
        };
    }

    public ExportFileResult ExportRevenuePdf(RevenueReportDto report)
    {
        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("BÁO CÁO DOANH THU HỆ THỐNG GIAO HÀNG ĐỒ ĂN").Bold().FontSize(14);
                    col.Item().Text($"Khoảng thời gian: {FormatDate(report.FromDate)} - {FormatDate(report.ToDate)}").FontSize(9);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCellStyle).Text("Kỳ thống kê").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Hóa đơn").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("COD (VNĐ)").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Online (VNĐ)").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Tổng (VNĐ)").Bold();
                        });

                        foreach (var item in report.ChiTietTheoKy)
                        {
                            table.Cell().Element(BodyCellStyle).Text(item.KyThongKe);
                            table.Cell().Element(BodyCellStyle).Text(item.SoHoaDonHopLe.ToString());
                            table.Cell().Element(BodyCellStyle).Text($"{item.DoanhThuCOD:N0}");
                            table.Cell().Element(BodyCellStyle).Text($"{item.DoanhThuOnline:N0}");
                            table.Cell().Element(BodyCellStyle).Text($"{item.TongDoanhThu:N0}");
                        }
                    });

                    col.Item().PaddingTop(12).Text($"Tổng số hóa đơn hợp lệ: {report.TongHoaDonHopLe}").Bold();
                    col.Item().Text($"Tổng doanh thu COD: {report.DoanhThuCOD:N0} VNĐ");
                    col.Item().Text($"Tổng doanh thu Online: {report.DoanhThuOnline:N0} VNĐ");
                    col.Item().Text($"TỔNG DOANH THU HỢP LỆ: {report.TongDoanhThu:N0} VNĐ").Bold().FontSize(11);
                    col.Item().Text($"Số hóa đơn hoàn tiền (loại trừ): {report.SoHoaDonHoanTien}");
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Trang ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return new ExportFileResult
        {
            Content = bytes,
            ContentType = "application/pdf",
            FileName = $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf"
        };
    }

    #endregion

    #region Order Exports

    public ExportFileResult ExportOrdersCsv(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO DANH SÁCH ĐƠN HÀNG");
        sb.AppendLine($"Từ ngày,{FormatDate(fromDate)},Đến ngày,{FormatDate(toDate)}");
        sb.AppendLine();
        sb.AppendLine("Mã đơn,Nhà hàng,Người nhận,Trạng thái đơn,Phương thức TT,Trạng thái TT,Tổng tiền (VNĐ),Ngày đặt");

        foreach (var r in rows)
        {
            sb.AppendLine($"{r.DonHangId},{EscapeCsv(r.TenNhaHang)},{EscapeCsv(r.TenNguoiNhan)},{r.TrangThaiDonHang},{r.PhuongThucThanhToan},{r.TrangThaiThanhToan},{r.TongTien:0.00},{r.NgayDat:yyyy-MM-dd HH:mm:ss}");
        }

        var validRevenue = rows
            .Where(r => r.TrangThaiThanhToan == PaymentStatuses.Paid && r.TrangThaiDonHang != OrderStatuses.Cancelled)
            .Sum(r => r.TongTien);

        sb.AppendLine();
        sb.AppendLine($"Tổng số đơn,{rows.Count},,,,Tổng doanh thu hợp lệ,{validRevenue:0.00}");

        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return new ExportFileResult
        {
            Content = bom.Concat(body).ToArray(),
            ContentType = "text/csv; charset=utf-8",
            FileName = $"BaoCaoDonHang_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv"
        };
    }

    public ExportFileResult ExportOrdersExcel(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Báo cáo đơn hàng");

        ws.Cell(1, 1).Value = "BÁO CÁO DANH SÁCH ĐƠN HÀNG";
        ws.Range(1, 1, 1, 8).Merge().Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Khoảng thời gian: {FormatDate(fromDate)} - {FormatDate(toDate)}";
        ws.Range(2, 1, 2, 8).Merge();

        var headers = new[] { "Mã đơn", "Nhà hàng", "Người nhận", "Trạng thái đơn", "Phương thức TT", "Trạng thái TT", "Tổng tiền (VNĐ)", "Ngày đặt" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(4, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.LightGray);
        }

        int row = 5;
        foreach (var r in rows)
        {
            ws.Cell(row, 1).Value = r.DonHangId;
            ws.Cell(row, 2).Value = r.TenNhaHang;
            ws.Cell(row, 3).Value = r.TenNguoiNhan;
            ws.Cell(row, 4).Value = r.TrangThaiDonHang;
            ws.Cell(row, 5).Value = r.PhuongThucThanhToan;
            ws.Cell(row, 6).Value = r.TrangThaiThanhToan;
            ws.Cell(row, 7).Value = r.TongTien;
            ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 8).Value = r.NgayDat.ToString("yyyy-MM-dd HH:mm");
            row++;
        }

        var validRevenue = rows
            .Where(r => r.TrangThaiThanhToan == PaymentStatuses.Paid && r.TrangThaiDonHang != OrderStatuses.Cancelled)
            .Sum(r => r.TongTien);

        ws.Cell(row, 1).Value = $"Tổng số đơn: {rows.Count}";
        ws.Cell(row, 6).Value = "Doanh thu hợp lệ:";
        ws.Cell(row, 7).Value = validRevenue;
        ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
        ws.Range(row, 1, row, 8).Style.Font.SetBold();
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return new ExportFileResult
        {
            Content = stream.ToArray(),
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            FileName = $"BaoCaoDonHang_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx"
        };
    }

    public ExportFileResult ExportOrdersPdf(IReadOnlyList<OrderReportRowDto> rows, DateTime? fromDate, DateTime? toDate)
    {
        var validRevenue = rows
            .Where(r => r.TrangThaiThanhToan == PaymentStatuses.Paid && r.TrangThaiDonHang != OrderStatuses.Cancelled)
            .Sum(r => r.TongTien);

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(9));

                page.Header().Column(col =>
                {
                    col.Item().Text("BÁO CÁO DANH SÁCH ĐƠN HÀNG").Bold().FontSize(14);
                    col.Item().Text($"Khoảng thời gian: {FormatDate(fromDate)} - {FormatDate(toDate)}").FontSize(9);
                });

                page.Content().PaddingVertical(8).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(45);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.8f);
                            columns.RelativeColumn(1.3f);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1.3f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCellStyle).Text("Mã đơn").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Nhà hàng").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Người nhận").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("TT Đơn").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("PTTT").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("TT Thanh toán").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Tổng tiền").Bold();
                            header.Cell().Element(HeaderCellStyle).Text("Ngày đặt").Bold();
                        });

                        foreach (var r in rows.Take(200))
                        {
                            table.Cell().Element(BodyCellStyle).Text(r.DonHangId.ToString());
                            table.Cell().Element(BodyCellStyle).Text(r.TenNhaHang);
                            table.Cell().Element(BodyCellStyle).Text(r.TenNguoiNhan);
                            table.Cell().Element(BodyCellStyle).Text(r.TrangThaiDonHang);
                            table.Cell().Element(BodyCellStyle).Text(r.PhuongThucThanhToan);
                            table.Cell().Element(BodyCellStyle).Text(r.TrangThaiThanhToan);
                            table.Cell().Element(BodyCellStyle).Text($"{r.TongTien:N0}");
                            table.Cell().Element(BodyCellStyle).Text(r.NgayDat.ToString("yyyy-MM-dd HH:mm"));
                        }
                    });

                    col.Item().PaddingTop(10).Text($"Tổng số đơn hàng: {rows.Count} | Tổng doanh thu hợp lệ: {validRevenue:N0} VNĐ").Bold();
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Trang ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return new ExportFileResult
        {
            Content = bytes,
            ContentType = "application/pdf",
            FileName = $"BaoCaoDonHang_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf"
        };
    }

    #endregion

    private static IContainer HeaderCellStyle(IContainer container)
        => container.Background(Colors.Grey.Lighten3).Border(0.5f).BorderColor(Colors.Grey.Medium).Padding(4);

    private static IContainer BodyCellStyle(IContainer container)
        => container.Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4);

    private static string FormatDate(DateTime? dt)
        => dt.HasValue ? dt.Value.ToString("dd/MM/yyyy") : "Tất cả";

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
