using System.Text;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using BTL_QLGiaoHangDoAn.Infrastructure.Export;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class AdminReportServiceTests
{
    private readonly Mock<IAdminReportRepository> _repoMock = new();
    private readonly Mock<IReportExportService> _exportMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();

    private AdminReportService CreateService() => new(
        _repoMock.Object,
        _exportMock.Object,
        _cacheMock.Object);

    [Fact]
    public async Task GetDashboardAsync_WhenCacheHit_ShouldNotQueryRepository()
    {
        var cached = new DashboardDto { TongNguoiDung = 100, TongDoanhThu = 5000000m };
        _cacheMock.Setup(c => c.GetAsync<DashboardDto>($"{CachePrefixes.Dashboard}summary", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        var service = CreateService();
        var result = await service.GetDashboardAsync();

        Assert.True(result.Success);
        Assert.Equal(5000000m, result.Data!.TongDoanhThu);
        _repoMock.Verify(r => r.GetDashboardAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetRevenueReportAsync_WhenFromDateGreaterThanToDate_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.GetRevenueReportAsync(new ReportFilterParameters
        {
            FromDate = new DateTime(2026, 12, 20),
            ToDate = new DateTime(2026, 12, 10)
        });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task GetOrderReportAsync_WithInvalidStatus_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.GetOrderReportAsync(new ReportFilterParameters { Status = "InvalidStatus" });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task GetCompletedOrdersReportAsync_WithInvalidPaymentMethod_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.GetCompletedOrdersReportAsync(new ReportFilterParameters { PaymentMethod = "Crypto" });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task ExportReportAsync_WithInvalidType_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.ExportReportAsync("csv", new ExportReportParameters { Type = "unknown" });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogsAsync_ShouldMapEmailAndReturnPaged()
    {
        var logs = new List<NhatKyHeThong>
        {
            new()
            {
                NhatKyHeThongId = 1,
                NguoiDungId = 1,
                HanhDong = "TAO_TAI_KHOAN",
                BangDuLieu = "NguoiDung",
                KhoaBanGhi = "5",
                ThoiGian = DateTime.UtcNow,
                NguoiDung = new NguoiDung { NguoiDungId = 1, Email = "admin@test.vn" }
            }
        };
        _repoMock.Setup(r => r.GetAuditLogsPagedAsync(It.IsAny<AuditLogQueryParameters>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((logs, 1));

        var service = CreateService();
        var result = await service.GetAuditLogsAsync(new AuditLogQueryParameters { Page = 1, PageSize = 10 });

        Assert.True(result.Success);
        Assert.Single(result.Data!.Items);
        Assert.Equal("admin@test.vn", result.Data.Items[0].EmailNguoiThucHien);
    }

    [Fact]
    public void ReportExportService_ShouldGenerateValidCsvExcelAndPdfBytes()
    {
        var exporter = new ReportExportService();
        var report = new RevenueReportDto
        {
            FromDate = new DateTime(2026, 12, 1),
            ToDate = new DateTime(2026, 12, 31),
            GroupBy = "day",
            TongDoanhThu = 250000m,
            DoanhThuCOD = 100000m,
            DoanhThuOnline = 150000m,
            TongHoaDonHopLe = 2,
            ChiTietTheoKy =
            [
                new RevenuePeriodItemDto
                {
                    KyThongKe = "2026-12-10",
                    SoHoaDonHopLe = 2,
                    DoanhThuCOD = 100000m,
                    DoanhThuOnline = 150000m,
                    TongDoanhThu = 250000m
                }
            ]
        };

        var csv = exporter.ExportRevenueCsv(report);
        var excel = exporter.ExportRevenueExcel(report);
        var pdf = exporter.ExportRevenuePdf(report);

        // CSV starts with UTF-8 BOM
        Assert.True(csv.Content.Length > 10);
        Assert.Equal(0xEF, csv.Content[0]);
        Assert.Equal(0xBB, csv.Content[1]);
        Assert.Equal(0xBF, csv.Content[2]);

        // Excel (.xlsx) is a ZIP archive starting with "PK"
        Assert.True(excel.Content.Length > 100);
        Assert.Equal((byte)'P', excel.Content[0]);
        Assert.Equal((byte)'K', excel.Content[1]);

        // PDF starts with "%PDF"
        Assert.True(pdf.Content.Length > 100);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf.Content, 0, 4));
    }
}
