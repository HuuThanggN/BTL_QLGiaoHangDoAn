using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Payments;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/invoices")]
[Route("api/invoices")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IHostEnvironment _environment;

    public InvoicesController(
        IInvoiceService invoiceService,
        ICurrentUserService currentUserService,
        IHostEnvironment environment)
    {
        _invoiceService = invoiceService;
        _currentUserService = currentUserService;
        _environment = environment;
    }

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpGet("my-invoices")]
    public async Task<IActionResult> GetMyInvoices(
        [FromQuery] InvoiceQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _invoiceService.GetMyInvoicesAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpGet("restaurant-invoices")]
    public async Task<IActionResult> GetRestaurantInvoices(
        [FromQuery] InvoiceQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _invoiceService.GetRestaurantInvoicesAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet]
    public async Task<IActionResult> GetAllInvoices(
        [FromQuery] InvoiceQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _invoiceService.GetAllInvoicesAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerRestaurantOrAdmin)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetInvoiceById(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _invoiceService.GetInvoiceByIdAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOrAdmin)]
    [HttpPost("{id:int}/confirm-cod")]
    public async Task<IActionResult> ConfirmCod(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _invoiceService.ConfirmCodAsync(
            id, _currentUserService.UserId.Value, isAdmin, ipAddress, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpPost("{id:int}/pay")]
    public async Task<IActionResult> InitiateOnlinePayment(
        int id,
        [FromBody] InitiatePaymentRequest? request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _invoiceService.InitiateOnlinePaymentAsync(
            id, request, _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerOrAdmin)]
    [HttpPost("{id:int}/simulate-payment-result")]
    public async Task<IActionResult> SimulatePaymentResult(
        int id,
        [FromBody] SimulatePaymentResultRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await _invoiceService.SimulatePaymentResultAsync(
            id,
            request,
            _currentUserService.UserId.Value,
            isAdmin,
            _environment.IsDevelopment(),
            ipAddress,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPost("{id:int}/refund")]
    public async Task<IActionResult> RequestRefund(
        int id,
        [FromBody] RefundInvoiceRequest? request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _invoiceService.RequestRefundAsync(
            id, request, _currentUserService.UserId.Value, ipAddress, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPost("{id:int}/simulate-refund-result")]
    public async Task<IActionResult> SimulateRefundResult(
        int id,
        [FromBody] SimulateRefundResultRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _invoiceService.SimulateRefundResultAsync(
            id,
            request,
            _currentUserService.UserId.Value,
            _environment.IsDevelopment(),
            ipAddress,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }
}
