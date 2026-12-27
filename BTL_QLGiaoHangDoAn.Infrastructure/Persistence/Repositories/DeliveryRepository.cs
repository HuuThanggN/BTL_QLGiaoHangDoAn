using System.Data;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class DeliveryRepository : IDeliveryRepository
{
    private readonly AppDbContext _context;

    public DeliveryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<GiaoHang> Items, int TotalCount)> GetPagedAsync(
        string? status,
        int? donHangId,
        int? nguoiGiaoHangId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.GiaoHangs
            .AsNoTracking()
            .Include(g => g.DonHang)
            .Include(g => g.NguoiGiaoHang)
                .ThenInclude(s => s!.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(g => g.TrangThaiGiaoHang == status);
        }

        if (donHangId.HasValue)
        {
            query = query.Where(g => g.DonHangId == donHangId.Value);
        }

        if (nguoiGiaoHangId.HasValue)
        {
            query = query.Where(g => g.NguoiGiaoHangId == nguoiGiaoHangId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(g => g.GiaoHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<GiaoHang?> GetByIdWithDetailsAsync(
        int giaoHangId,
        CancellationToken cancellationToken = default)
        => await _context.GiaoHangs
            .Include(g => g.DonHang)
                .ThenInclude(d => d.NhaHang)
            .Include(g => g.NguoiGiaoHang)
                .ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(g => g.GiaoHangId == giaoHangId, cancellationToken);

    public async Task<NguoiGiaoHang?> GetShipperByIdWithUserAsync(
        int nguoiGiaoHangId,
        CancellationToken cancellationToken = default)
        => await _context.NguoiGiaoHangs
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.NguoiGiaoHangId == nguoiGiaoHangId, cancellationToken);

    public async Task<NguoiGiaoHang?> GetShipperByUserIdWithUserAsync(
        int nguoiDungId,
        CancellationToken cancellationToken = default)
        => await _context.NguoiGiaoHangs
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.NguoiDungId == nguoiDungId, cancellationToken);

    public async Task<bool> HasActiveDeliveryForOrderAsync(
        int donHangId,
        CancellationToken cancellationToken = default)
        => await _context.GiaoHangs.AnyAsync(
            g => g.DonHangId == donHangId &&
                 DeliveryStatuses.Active.Contains(g.TrangThaiGiaoHang),
            cancellationToken);

    public async Task UpdateDeliveryAsync(
        GiaoHang giaoHang,
        CancellationToken cancellationToken = default)
    {
        _context.GiaoHangs.Update(giaoHang);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<GiaoHang> CreateReassignedDeliveryAsync(
        GiaoHang newDelivery,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var hasActive = await _context.GiaoHangs.AnyAsync(
                g => g.DonHangId == newDelivery.DonHangId &&
                     DeliveryStatuses.Active.Contains(g.TrangThaiGiaoHang),
                cancellationToken);

            if (hasActive)
            {
                throw new InvalidOperationException("Đơn hàng đã có một lượt giao hàng khác đang hoạt động.");
            }

            await _context.GiaoHangs.AddAsync(newDelivery, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return newDelivery;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateDeliveryAndOrderStatusAsync(
        GiaoHang giaoHang,
        DonHang donHang,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _context.GiaoHangs.Update(giaoHang);
            _context.DonHangs.Update(donHang);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task AddLocationAsync(
        LichSuViTriGiaoHang location,
        CancellationToken cancellationToken = default)
    {
        await _context.LichSuViTriGiaoHangs.AddAsync(location, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LichSuViTriGiaoHang>> GetLocationsByDeliveryIdAsync(
        int giaoHangId,
        CancellationToken cancellationToken = default)
        => await _context.LichSuViTriGiaoHangs
            .AsNoTracking()
            .Where(l => l.GiaoHangId == giaoHangId)
            .OrderByDescending(l => l.ThoiGianCapNhat)
            .ThenByDescending(l => l.LichSuViTriGiaoHangId)
            .ToListAsync(cancellationToken);

    public async Task<LichSuViTriGiaoHang?> GetLatestLocationByDeliveryIdAsync(
        int giaoHangId,
        CancellationToken cancellationToken = default)
        => await _context.LichSuViTriGiaoHangs
            .AsNoTracking()
            .Where(l => l.GiaoHangId == giaoHangId)
            .OrderByDescending(l => l.ThoiGianCapNhat)
            .ThenByDescending(l => l.LichSuViTriGiaoHangId)
            .FirstOrDefaultAsync(cancellationToken);
}
