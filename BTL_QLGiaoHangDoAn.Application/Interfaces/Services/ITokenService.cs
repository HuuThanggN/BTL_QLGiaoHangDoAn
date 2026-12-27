using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(NguoiDung user);
    (string RawToken, string HashedToken, DateTime ExpiresAt) GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
}
