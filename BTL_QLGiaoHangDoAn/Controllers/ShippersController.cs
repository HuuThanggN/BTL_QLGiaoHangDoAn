using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Shippers;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/shippers")]
[Route("api/shippers")]
[Authorize(Policy = AppPolicies.AdminOnly)]
public class ShippersController : ControllerBase
{
    private readonly IShipperService _shipperService;
    private readonly ICurrentUserService _currentUserService;

    public ShippersController(IShipperService shipperService, ICurrentUserService currentUserService)
    {
        _shipperService = shipperService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> GetShippers(
        [FromQuery] ShipperQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _shipperService.GetShippersAsync(query, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDeleteShipper(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _shipperService.SoftDeleteShipperAsync(
            id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreShipper(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _shipperService.RestoreShipperAsync(
            id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
