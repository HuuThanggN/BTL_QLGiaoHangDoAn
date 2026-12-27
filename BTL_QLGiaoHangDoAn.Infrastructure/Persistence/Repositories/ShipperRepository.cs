using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class ShipperRepository : IShipperRepository
{
    private static readonly string[] BlockingDeliveryStatuses =
    [
        DeliveryStatuses.Assigned,
        DeliveryStatuses.Accepted,
        DeliveryStatuses.PickedUp,
        DeliveryStatuses.Delivering
    ];

    private readonly AppDbContext _context;

    public ShipperRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<NguoiGiaoHang> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        bool? trangThaiHoatDong,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NguoiGiaoHangs
            .AsNoTracking()
            .Include(s => s.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(s =>
                (s.BienSoXe != null && s.BienSoXe.Contains(kw)) ||
                (s.LoaiPhuongTien != null && s.LoaiPhuongTien.Contains(kw)) ||
                s.NguoiDung.HoTen.Contains(kw) ||
                s.NguoiDung.Email.Contains(kw));
        }

        if (trangThaiHoatDong.HasValue)
        {
            query = query.Where(s => s.TrangThaiHoatDong == trangThaiHoatDong.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(s => s.NgayTao)
            .ThenByDescending(s => s.NguoiGiaoHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<NguoiGiaoHang?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NguoiGiaoHangs
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.NguoiGiaoHangId == id, cancellationToken);

    public async Task<NguoiGiaoHang?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.NguoiGiaoHangs
            .IgnoreQueryFilters()
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.NguoiGiaoHangId == id, cancellationToken);

    public async Task<bool> HasActiveDeliveriesAsync(int nguoiGiaoHangId, CancellationToken cancellationToken = default)
        => await _context.GiaoHangs.AnyAsync(
            g => g.NguoiGiaoHangId == nguoiGiaoHangId && BlockingDeliveryStatuses.Contains(g.TrangThaiGiaoHang),
            cancellationToken);

    public async Task<bool> IsOwnerUserActiveAsync(int nguoiDungId, CancellationToken cancellationToken = default)
        => await _context.NguoiDungs.AnyAsync(u => u.NguoiDungId == nguoiDungId, cancellationToken);

    public async Task UpdateAsync(NguoiGiaoHang shipper, CancellationToken cancellationToken = default)
    {
        _context.NguoiGiaoHangs.Update(shipper);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
