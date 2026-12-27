using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Auth;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class AuthService : IAuthService
{
    private const string DefaultCustomerRole = "Customer";

    private readonly IAuthRepository _authRepository;
    private readonly IPasswordService _passwordService;
    private readonly ITokenService _tokenService;

    public AuthService(
        IAuthRepository authRepository,
        IPasswordService passwordService,
        ITokenService tokenService)
    {
        _authRepository = authRepository;
        _passwordService = passwordService;
        _tokenService = tokenService;
    }

    public async Task<ServiceResult<UserInfoDto>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await _authRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            return ServiceResult<UserInfoDto>.Fail("Email đã được sử dụng.", 409);
        }

        var user = new NguoiDung
        {
            HoTen = request.HoTen.Trim(),
            Email = normalizedEmail,
            MatKhau = _passwordService.HashPassword(request.MatKhau),
            SoDienThoai = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim(),
            DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim(),
            // Tài khoản đăng ký công khai luôn mặc định là Customer.
            VaiTro = DefaultCustomerRole,
            TrangThai = true,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false
        };

        await _authRepository.AddUserAsync(user, cancellationToken);

        return ServiceResult<UserInfoDto>.Ok(MapToUserInfo(user), "Đăng ký tài khoản thành công.", 201);
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _authRepository.GetUserByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !_passwordService.VerifyPassword(request.MatKhau, user.MatKhau))
        {
            return ServiceResult<AuthResponse>.Fail("Email hoặc mật khẩu không chính xác.", 401);
        }

        if (!user.TrangThai)
        {
            return ServiceResult<AuthResponse>.Fail("Tài khoản đã bị khóa hoặc ngừng hoạt động.", 403);
        }

        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(user);
        var (rawRefreshToken, hashedRefreshToken, refreshExpiresAt) = _tokenService.GenerateRefreshToken();

        var session = new PhienLamMoi
        {
            NguoiDungId = user.NguoiDungId,
            Token = hashedRefreshToken,
            NgayTao = DateTime.UtcNow,
            NgayHetHan = refreshExpiresAt,
            DiaChiIP = TrimOrNull(ipAddress, 45),
            ThietBi = TrimOrNull(deviceInfo, 255)
        };

        await _authRepository.AddRefreshSessionAsync(session, cancellationToken);

        var response = new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = rawRefreshToken,
            RefreshTokenExpiresAt = refreshExpiresAt,
            User = MapToUserInfo(user)
        };

        return ServiceResult<AuthResponse>.Ok(response, "Đăng nhập thành công.");
    }

    public async Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ServiceResult<AuthResponse>.Fail("Refresh Token không hợp lệ.", 401);
        }

        var currentHashedToken = _tokenService.HashRefreshToken(request.RefreshToken.Trim());
        var (newRawRefreshToken, newHashedRefreshToken, newRefreshExpiresAt) = _tokenService.GenerateRefreshToken();

        var rotation = await _authRepository.RotateRefreshTokenAsync(
            currentHashedToken,
            newHashedRefreshToken,
            newRefreshExpiresAt,
            TrimOrNull(ipAddress, 45),
            TrimOrNull(deviceInfo, 255),
            cancellationToken);

        if (!rotation.Success || rotation.User is null)
        {
            return ServiceResult<AuthResponse>.Fail(rotation.Message, rotation.StatusCode);
        }

        var (newAccessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(rotation.User);

        var response = new AuthResponse
        {
            AccessToken = newAccessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = newRawRefreshToken,
            RefreshTokenExpiresAt = newRefreshExpiresAt,
            User = MapToUserInfo(rotation.User)
        };

        return ServiceResult<AuthResponse>.Ok(response, "Làm mới token thành công.");
    }

    public async Task<ServiceResult> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ServiceResult.Fail("Refresh Token không hợp lệ.", 400);
        }

        var hashedToken = _tokenService.HashRefreshToken(request.RefreshToken.Trim());
        var (found, alreadyRevoked) = await _authRepository.RevokeRefreshTokenAsync(hashedToken, cancellationToken);

        if (!found)
        {
            return ServiceResult.Fail("Refresh Token không hợp lệ.", 401);
        }

        if (alreadyRevoked)
        {
            return ServiceResult.Ok("Phiên đăng nhập đã được thu hồi trước đó.");
        }

        return ServiceResult.Ok("Đăng xuất thành công.");
    }

    private static UserInfoDto MapToUserInfo(NguoiDung user) => new()
    {
        NguoiDungId = user.NguoiDungId,
        HoTen = user.HoTen,
        Email = user.Email,
        SoDienThoai = user.SoDienThoai,
        DiaChi = user.DiaChi,
        VaiTro = user.VaiTro,
        TrangThai = user.TrangThai
    };

    private static string? TrimOrNull(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
