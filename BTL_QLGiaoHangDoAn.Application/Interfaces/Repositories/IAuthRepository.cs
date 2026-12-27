using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IAuthRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<NguoiDung?> GetUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddUserAsync(NguoiDung user, CancellationToken cancellationToken = default);
    Task AddRefreshSessionAsync(PhienLamMoi session, CancellationToken cancellationToken = default);

    Task<(bool Success, int StatusCode, string Message, NguoiDung? User)> RotateRefreshTokenAsync(
        string currentHashedToken,
        string newHashedToken,
        DateTime newExpiresAt,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default);

    Task<(bool Found, bool AlreadyRevoked)> RevokeRefreshTokenAsync(
        string hashedToken,
        CancellationToken cancellationToken = default);
}
