using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<NguoiDung> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        string? role,
        bool? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NguoiDungs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(u => u.HoTen.Contains(term) || u.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(u => u.VaiTro == role);
        }

        if (status.HasValue)
        {
            query = query.Where(u => u.TrangThai == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(u => u.NgayTao)
            .ThenBy(u => u.NguoiDungId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<NguoiDung?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs.FirstOrDefaultAsync(u => u.NguoiDungId == id, cancellationToken);

    public async Task<NguoiDung?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.NguoiDungId == id, cancellationToken);

    public async Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
        => await _context.NguoiDungs
            .CountAsync(u => u.VaiTro == AppRoles.Admin && u.TrangThai, cancellationToken);

    public async Task AddAsync(NguoiDung user, CancellationToken cancellationToken = default)
    {
        await _context.NguoiDungs.AddAsync(user, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(NguoiDung user, CancellationToken cancellationToken = default)
    {
        _context.NguoiDungs.Update(user);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeActiveRefreshTokensAsync(int nguoiDungId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await _context.PhienLamMois
            .Where(p => p.NguoiDungId == nguoiDungId && p.NgayThuHoi == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.NgayThuHoi, now), cancellationToken);
    }
}
