using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Auth;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IAuthService
{
    Task<ServiceResult<UserInfoDto>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default);
}
