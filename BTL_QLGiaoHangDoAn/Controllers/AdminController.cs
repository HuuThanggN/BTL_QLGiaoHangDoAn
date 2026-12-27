using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
[Route("api/admin")]
[Authorize(Policy = AppPolicies.AdminOnly)]
public class AdminController : ControllerBase
{
    private readonly IAdminReportService _adminReportService;

    public AdminController(IAdminReportService adminReportService)
    {
        _adminReportService = adminReportService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetDashboardAsync(cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("reports/revenue")]
    public async Task<IActionResult> GetRevenueReport(
        [FromQuery] ReportFilterParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetRevenueReportAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("reports/orders")]
    public async Task<IActionResult> GetOrderReport(
        [FromQuery] ReportFilterParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetOrderReportAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("reports/restaurants")]
    public async Task<IActionResult> GetRestaurantReport(
        [FromQuery] ReportFilterParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetRestaurantReportAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("reports/completed-orders")]
    public async Task<IActionResult> GetCompletedOrdersReport(
        [FromQuery] ReportFilterParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetCompletedOrdersReportAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [EnableRateLimiting(SystemFoundationExtensions.ExportRateLimitPolicy)]
    [HttpGet("reports/export/csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] ExportReportParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.ExportReportAsync("csv", query, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return StatusCode(result.StatusCode, result);
        }

        return File(result.Data.Content, result.Data.ContentType, result.Data.FileName);
    }

    [EnableRateLimiting(SystemFoundationExtensions.ExportRateLimitPolicy)]
    [HttpGet("reports/export/excel")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] ExportReportParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.ExportReportAsync("excel", query, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return StatusCode(result.StatusCode, result);
        }

        return File(result.Data.Content, result.Data.ContentType, result.Data.FileName);
    }

    [EnableRateLimiting(SystemFoundationExtensions.ExportRateLimitPolicy)]
    [HttpGet("reports/export/pdf")]
    public async Task<IActionResult> ExportPdf(
        [FromQuery] ExportReportParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.ExportReportAsync("pdf", query, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return StatusCode(result.StatusCode, result);
        }

        return File(result.Data.Content, result.Data.ContentType, result.Data.FileName);
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] AuditLogQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetAuditLogsAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("data-versions")]
    public async Task<IActionResult> GetDataVersions(
        [FromQuery] DataVersionQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _adminReportService.GetDataVersionsAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("data-versions/{bangDuLieu}/{khoaBanGhi}")]
    public async Task<IActionResult> GetRecordTimeline(
        string bangDuLieu,
        string khoaBanGhi,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _adminReportService.GetRecordTimelineAsync(
            bangDuLieu, khoaBanGhi, page, pageSize, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
