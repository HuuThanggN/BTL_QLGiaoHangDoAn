using System.Security.Claims;
using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Auth;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [EnableRateLimiting(SystemFoundationExtensions.AuthRateLimitPolicy)]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [EnableRateLimiting(SystemFoundationExtensions.AuthRateLimitPolicy)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var deviceInfo = Request.Headers.UserAgent.ToString();

        var result = await _authService.LoginAsync(request, ipAddress, deviceInfo, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [EnableRateLimiting(SystemFoundationExtensions.AuthRateLimitPolicy)]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var deviceInfo = Request.Headers.UserAgent.ToString();

        var result = await _authService.RefreshTokenAsync(request, ipAddress, deviceInfo, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LogoutAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        var nguoiDungId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("NguoiDungId");
        var email = User.FindFirstValue(ClaimTypes.Email);
        var hoTen = User.FindFirstValue(ClaimTypes.Name);
        var vaiTro = User.FindFirstValue(ClaimTypes.Role);

        return Ok(new
        {
            NguoiDungId = nguoiDungId,
            HoTen = hoTen,
            Email = email,
            VaiTro = vaiTro,
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false,
            IsInRoleMatched = !string.IsNullOrEmpty(vaiTro) && User.IsInRole(vaiTro)
        });
    }
}
