using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/foods")]
[Route("api/foods")]
public class FoodsController : ControllerBase
{
    private readonly IMenuService _menuService;
    private readonly ICurrentUserService _currentUserService;

    public FoodsController(IMenuService menuService, ICurrentUserService currentUserService)
    {
        _menuService = menuService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.CustomerRestaurantOrAdmin)]
    [HttpGet]
    public async Task<IActionResult> GetFoods(
        [FromQuery] FoodQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _menuService.GetFoodsAsync(
            query,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.CustomerRestaurantOrAdmin)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetFoodById(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _menuService.GetFoodByIdAsync(
            id,
            _currentUserService.UserId.Value,
            _currentUserService.Role,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPost]
    public async Task<IActionResult> CreateFood(
        [FromBody] CreateFoodRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.CreateFoodAsync(request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateFood(
        int id,
        [FromBody] UpdateFoodRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.UpdateFoodAsync(id, request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateFoodStatus(
        int id,
        [FromBody] UpdateFoodStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.UpdateFoodStatusAsync(id, request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteFood(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.DeleteFoodAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreFood(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.RestoreFoodAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
