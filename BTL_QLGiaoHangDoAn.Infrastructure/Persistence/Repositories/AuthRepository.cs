using System.Data;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class AuthRepository : IAuthRepository
{
    private readonly AppDbContext _context;

    public AuthRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task<NguoiDung?> GetUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task AddUserAsync(NguoiDung user, CancellationToken cancellationToken = default)
    {
        await _context.NguoiDungs.AddAsync(user, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRefreshSessionAsync(PhienLamMoi session, CancellationToken cancellationToken = default)
    {
        await _context.PhienLamMois.AddAsync(session, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(bool Success, int StatusCode, string Message, NguoiDung? User)> RotateRefreshTokenAsync(
        string currentHashedToken,
        string newHashedToken,
        DateTime newExpiresAt,
        string? ipAddress,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var session = await _context.PhienLamMois
            .Include(p => p.NguoiDung)
            .FirstOrDefaultAsync(p => p.Token == currentHashedToken, cancellationToken);

        if (session is null)
        {
            return (false, 401, "Refresh Token không hợp lệ.", null);
        }

        if (session.NgayThuHoi is not null)
        {
            return (false, 401, "Refresh Token đã bị thu hồi và không thể sử dụng lại.", null);
        }

        var now = DateTime.UtcNow;
        if (session.NgayHetHan <= now)
        {
            return (false, 401, "Refresh Token đã hết hạn.", null);
        }

        var user = session.NguoiDung;
        if (user is null || user.IsDeleted || !user.TrangThai)
        {
            return (false, 403, "Tài khoản không còn hoạt động.", null);
        }

        session.NgayThuHoi = now;
        session.TokenThayThe = newHashedToken;

        var newSession = new PhienLamMoi
        {
            NguoiDungId = user.NguoiDungId,
            Token = newHashedToken,
            NgayTao = now,
            NgayHetHan = newExpiresAt,
            DiaChiIP = ipAddress,
            ThietBi = deviceInfo
        };

        await _context.PhienLamMois.AddAsync(newSession, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (true, 200, "Làm mới token thành công.", user);
    }

    public async Task<(bool Found, bool AlreadyRevoked)> RevokeRefreshTokenAsync(
        string hashedToken,
        CancellationToken cancellationToken = default)
    {
        var session = await _context.PhienLamMois
            .FirstOrDefaultAsync(p => p.Token == hashedToken, cancellationToken);

        if (session is null)
        {
            return (false, false);
        }

        if (session.NgayThuHoi is not null)
        {
            return (true, true);
        }

        session.NgayThuHoi = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return (true, false);
    }
}
