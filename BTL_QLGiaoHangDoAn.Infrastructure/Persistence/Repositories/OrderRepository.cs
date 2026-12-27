using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;

    public OrderRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<MonAn>> GetFoodsForOrderAsync(
        IEnumerable<int> monAnIds,
        CancellationToken cancellationToken = default)
    {
        var ids = monAnIds.Distinct().ToList();
        return await _context.MonAns
            .AsNoTracking()
            .Include(m => m.ThucDon)
            .Include(m => m.DanhMucMonAn)
            .Where(m => ids.Contains(m.MonAnId))
            .ToListAsync(cancellationToken);
    }

    public async Task<DonHang> CreateOrderWithItemsAsync(
        DonHang donHang,
        IEnumerable<ChiTietDonHang> chiTietDonHangs,
        HoaDon hoaDon,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _context.DonHangs.AddAsync(donHang, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var details = chiTietDonHangs.ToList();
            foreach (var item in details)
            {
                item.DonHangId = donHang.DonHangId;
            }

            await _context.ChiTietDonHangs.AddRangeAsync(details, cancellationToken);

            hoaDon.DonHangId = donHang.DonHangId;
            await _context.HoaDons.AddAsync(hoaDon, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            donHang.ChiTietDonHangs = details;
            donHang.HoaDon = hoaDon;
            return donHang;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(IReadOnlyList<DonHang> Items, int TotalCount)> GetPagedAsync(
        int? nguoiDungId,
        int? nhaHangId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.NhaHang)
            .AsQueryable();

        if (nguoiDungId.HasValue)
        {
            query = query.Where(d => d.NguoiDungId == nguoiDungId.Value);
        }

        if (nhaHangId.HasValue)
        {
            query = query.Where(d => d.NhaHangId == nhaHangId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(d => d.TrangThaiDonHang == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<DonHang?> GetByIdWithDetailsAsync(
        int donHangId,
        CancellationToken cancellationToken = default)
        => await _context.DonHangs
            .Include(d => d.NhaHang)
            .Include(d => d.ChiTietDonHangs)
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId, cancellationToken);

    public async Task UpdateAsync(
        DonHang donHang,
        CancellationToken cancellationToken = default)
    {
        _context.DonHangs.Update(donHang);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ConfirmOrderWithDeliveryAsync(
        DonHang donHang,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _context.DonHangs.Update(donHang);

            var hasActiveDelivery = await _context.GiaoHangs.AnyAsync(
                g => g.DonHangId == donHang.DonHangId &&
                     DeliveryStatuses.Active.Contains(g.TrangThaiGiaoHang),
                cancellationToken);

            if (!hasActiveDelivery)
            {
                var delivery = new GiaoHang
                {
                    DonHangId = donHang.DonHangId,
                    NguoiGiaoHangId = null,
                    TrangThaiGiaoHang = DeliveryStatuses.Pending
                };
                await _context.GiaoHangs.AddAsync(delivery, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
