using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Orders;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/orders")]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUserService;

    public OrdersController(IOrderService orderService, ICurrentUserService currentUserService)
    {
        _orderService = orderService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpPost]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.CreateOrderAsync(request, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpGet("my-orders")]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] OrderQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.GetMyOrdersAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpGet("restaurant-orders")]
    public async Task<IActionResult> GetRestaurantOrders(
        [FromQuery] OrderQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.GetRestaurantOrdersAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] OrderQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetAllOrdersAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerRestaurantOrAdmin)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrderById(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.GetOrderByIdAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> CancelOrder(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.CancelOrderAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpPatch("{id:int}/confirm")]
    public async Task<IActionResult> ConfirmOrder(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.ConfirmOrderAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpPatch("{id:int}/reject")]
    public async Task<IActionResult> RejectOrder(
        int id,
        [FromBody] RejectOrderRequest? request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.RejectOrderAsync(id, request, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _orderService.UpdateRestaurantOrderStatusAsync(
            id, request, _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }
}
