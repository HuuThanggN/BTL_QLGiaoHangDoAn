using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class RestaurantRepository : IRestaurantRepository
{
    private readonly AppDbContext _context;

    public RestaurantRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<NhaHang> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        bool? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NhaHangs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(n => n.TenNhaHang.Contains(term) || n.DiaChi.Contains(term));
        }

        if (status.HasValue)
        {
            query = query.Where(n => n.TrangThai == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(n => n.NgayTao)
            .ThenBy(n => n.NhaHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<NhaHang?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NhaHangs.FirstOrDefaultAsync(n => n.NhaHangId == id, cancellationToken);

    public async Task<NhaHang?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NhaHangs.IgnoreQueryFilters().FirstOrDefaultAsync(n => n.NhaHangId == id, cancellationToken);

    public async Task<NhaHang?> GetByOwnerUserIdAsync(int nguoiDungId, CancellationToken cancellationToken = default)
        => await _context.NhaHangs.AsNoTracking()
            .FirstOrDefaultAsync(n => n.NguoiDungId == nguoiDungId, cancellationToken);

    private static readonly string[] ActiveOrderStatuses =
    [
        OrderStatuses.Pending,
        OrderStatuses.Confirmed,
        OrderStatuses.Preparing,
        OrderStatuses.ReadyForPickup,
        OrderStatuses.Delivering
    ];

    public async Task<bool> OwnerHasRestaurantAsync(int nguoiDungId, CancellationToken cancellationToken = default)
        => await _context.NhaHangs
            .IgnoreQueryFilters()
            .AnyAsync(n => n.NguoiDungId == nguoiDungId, cancellationToken);

    public async Task<bool> HasActiveOrdersAsync(int nhaHangId, CancellationToken cancellationToken = default)
        => await _context.DonHangs.AnyAsync(
            d => d.NhaHangId == nhaHangId && ActiveOrderStatuses.Contains(d.TrangThaiDonHang),
            cancellationToken);

    public async Task AddAsync(NhaHang nhaHang, CancellationToken cancellationToken = default)
    {
        await _context.NhaHangs.AddAsync(nhaHang, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(NhaHang nhaHang, CancellationToken cancellationToken = default)
    {
        _context.NhaHangs.Update(nhaHang);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
