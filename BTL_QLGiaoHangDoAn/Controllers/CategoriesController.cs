using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/categories")]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly IMenuService _menuService;
    private readonly ICurrentUserService _currentUserService;

    public CategoriesController(IMenuService menuService, ICurrentUserService currentUserService)
    {
        _menuService = menuService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpGet]
    public async Task<IActionResult> GetCategories(
        [FromQuery] CategoryQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.GetCategoriesAsync(query, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPost]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.CreateCategoryAsync(request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCategory(
        int id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.UpdateCategoryAsync(id, request, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCategory(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.DeleteCategoryAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreCategory(int id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _menuService.RestoreCategoryAsync(id, _currentUserService.UserId.Value, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
