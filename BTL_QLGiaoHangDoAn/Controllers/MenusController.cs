using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/menus")]
[Route("api/menus")]
public class MenusController : ControllerBase
{
    private readonly IMenuService _menuService;
    private readonly ICurrentUserService _currentUserService;

    public MenusController(IMenuService menuService, ICurrentUserService currentUserService)
    {
        _menuService = menuService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpGet]
    public async Task<IActionResult> GetMenus(
        [FromQuery] MenuQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.GetMenusAsync(query, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpGet("my-menu")]
    public async Task<IActionResult> GetMyMenu(
        [FromQuery] MenuQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _menuService.GetMyMenusAsync(query, _currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPost]
    public async Task<IActionResult> CreateMenu(
        [FromBody] CreateMenuRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.CreateMenuAsync(request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateMenu(
        int id,
        [FromBody] UpdateMenuRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.UpdateMenuAsync(id, request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteMenu(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.DeleteMenuAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreMenu(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.RestoreMenuAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
