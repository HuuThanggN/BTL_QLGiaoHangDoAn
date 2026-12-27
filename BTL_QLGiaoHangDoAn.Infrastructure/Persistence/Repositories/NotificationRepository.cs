using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _context;

    public NotificationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<ThongBao> Items, int TotalCount)> GetPagedByUserAsync(
        int nguoiDungId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ThongBaos
            .AsNoTracking()
            .Where(t => t.NguoiDungId == nguoiDungId);

        if (isRead.HasValue)
        {
            query = query.Where(t => t.DaDoc == isRead.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.NgayTao)
            .ThenByDescending(t => t.ThongBaoId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<int> GetUnreadCountAsync(int nguoiDungId, CancellationToken cancellationToken = default)
        => await _context.ThongBaos
            .AsNoTracking()
            .CountAsync(t => t.NguoiDungId == nguoiDungId && !t.DaDoc, cancellationToken);

    public async Task<ThongBao?> GetByIdAsync(int thongBaoId, CancellationToken cancellationToken = default)
        => await _context.ThongBaos.FirstOrDefaultAsync(t => t.ThongBaoId == thongBaoId, cancellationToken);

    public async Task<ThongBao> AddAsync(ThongBao entity, CancellationToken cancellationToken = default)
    {
        await _context.ThongBaos.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task UpdateAsync(ThongBao entity, CancellationToken cancellationToken = default)
    {
        _context.ThongBaos.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> MarkAllAsReadAsync(int nguoiDungId, CancellationToken cancellationToken = default)
        => await _context.ThongBaos
            .Where(t => t.NguoiDungId == nguoiDungId && !t.DaDoc)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.DaDoc, true), cancellationToken);

    public async Task DeleteAsync(ThongBao entity, CancellationToken cancellationToken = default)
    {
        _context.ThongBaos.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
