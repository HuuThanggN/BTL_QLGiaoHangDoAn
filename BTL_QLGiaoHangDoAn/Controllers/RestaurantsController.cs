using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/restaurants")]
[Route("api/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;
    private readonly ICurrentUserService _currentUserService;

    public RestaurantsController(
        IRestaurantService restaurantService,
        ICurrentUserService currentUserService)
    {
        _restaurantService = restaurantService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.AdminOrCustomer)]
    [HttpGet]
    public async Task<IActionResult> GetRestaurants(
        [FromQuery] RestaurantQueryParameters query,
        CancellationToken cancellationToken)
    {
        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _restaurantService.GetRestaurantsAsync(query, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOrCustomer)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRestaurantById(
        int id,
        CancellationToken cancellationToken)
    {
        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _restaurantService.GetRestaurantByIdAsync(id, isAdmin, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpGet("my-restaurant")]
    public async Task<IActionResult> GetMyRestaurant(CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null)
        {
            return Unauthorized();
        }

        var result = await _restaurantService.GetMyRestaurantAsync(
            _currentUserService.UserId.Value,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPost]
    public async Task<IActionResult> CreateRestaurant(
        [FromBody] CreateRestaurantRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _restaurantService.CreateRestaurantAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateRestaurant(
        int id,
        [FromBody] UpdateRestaurantRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null)
        {
            return Unauthorized();
        }

        var isAdmin = _currentUserService.IsInRole(AppRoles.Admin);
        var result = await _restaurantService.UpdateRestaurantAsync(
            id,
            request,
            _currentUserService.UserId.Value,
            isAdmin,
            cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateRestaurantStatus(
        int id,
        [FromBody] UpdateRestaurantStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _restaurantService.UpdateRestaurantStatusAsync(id, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDeleteRestaurant(int id, CancellationToken cancellationToken)
    {
        var result = await _restaurantService.SoftDeleteRestaurantAsync(id, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreRestaurant(int id, CancellationToken cancellationToken)
    {
        var result = await _restaurantService.RestoreRestaurantAsync(id, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
