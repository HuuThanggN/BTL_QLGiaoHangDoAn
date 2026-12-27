using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Seed;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Auth;

public class PasswordService : IPasswordService
{
    public string HashPassword(string password)
        => PasswordHasherHelper.HashPassword(password);

    public bool VerifyPassword(string password, string storedHash)
        => PasswordHasherHelper.VerifyPassword(password, storedHash);
}
