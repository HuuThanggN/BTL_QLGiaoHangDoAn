using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Deliveries;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/deliveries")]
[Route("api/deliveries")]
public class DeliveriesController : ControllerBase
{
    private readonly IDeliveryService _deliveryService;
    private readonly ICurrentUserService _currentUserService;

    public DeliveriesController(
        IDeliveryService deliveryService,
        ICurrentUserService currentUserService)
    {
        _deliveryService = deliveryService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet]
    public async Task<IActionResult> GetAllDeliveries(
        [FromQuery] DeliveryQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _deliveryService.GetAllDeliveriesAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpGet("my-deliveries")]
    public async Task<IActionResult> GetMyDeliveries(
        [FromQuery] DeliveryQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.GetMyDeliveriesAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDeliveryById(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.GetDeliveryByIdAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPost("{id:int}/assign")]
    public async Task<IActionResult> AssignShipper(
        int id,
        [FromBody] AssignShipperRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _deliveryService.AssignShipperAsync(id, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/accept")]
    public async Task<IActionResult> AcceptDelivery(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.AcceptDeliveryAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/reject")]
    public async Task<IActionResult> RejectDelivery(
        int id,
        [FromBody] RejectDeliveryRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.RejectDeliveryAsync(id, request, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/pickup")]
    public async Task<IActionResult> PickupDelivery(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.PickupDeliveryAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/start")]
    public async Task<IActionResult> StartDelivery(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.StartDeliveryAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/complete")]
    public async Task<IActionResult> CompleteDelivery(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.CompleteDeliveryAsync(id, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPatch("{id:int}/fail")]
    public async Task<IActionResult> FailDelivery(
        int id,
        [FromBody] FailDeliveryRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.FailDeliveryAsync(id, request, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpPost("{id:int}/locations")]
    public async Task<IActionResult> AddLocation(
        int id,
        [FromBody] AddDeliveryLocationRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.AddLocationAsync(id, request, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("{id:int}/locations")]
    public async Task<IActionResult> GetLocations(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.GetLocationsAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("{id:int}/locations/latest")]
    public async Task<IActionResult> GetLatestLocation(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _deliveryService.GetLatestLocationAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }
}
