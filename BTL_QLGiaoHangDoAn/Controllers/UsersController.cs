using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Users;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/users")]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUserService;

    public UsersController(IUserService userService, ICurrentUserService currentUserService)
    {
        _userService = userService;
        _currentUserService = currentUserService;
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] UserQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetUsersAsync(query, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUserById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserByIdAsync(id, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPost]
    public async Task<IActionResult> CreateUser(
        [FromBody] AdminCreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.CreateUserAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(
        int id,
        [FromBody] AdminUpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateUserAsync(id, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateUserStatus(
        int id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateUserStatusAsync(id, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null)
        {
            return Unauthorized();
        }

        var result = await _userService.GetMyProfileAsync(_currentUserService.UserId.Value, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateMyProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null)
        {
            return Unauthorized();
        }

        var result = await _userService.UpdateMyProfileAsync(_currentUserService.UserId.Value, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDeleteUser(int id, CancellationToken cancellationToken)
    {
        var result = await _userService.SoftDeleteUserAsync(id, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> RestoreUser(int id, CancellationToken cancellationToken)
    {
        var result = await _userService.RestoreUserAsync(id, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
