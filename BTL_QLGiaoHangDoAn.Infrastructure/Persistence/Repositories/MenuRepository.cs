using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class MenuRepository : IMenuRepository
{
    private readonly AppDbContext _context;

    public MenuRepository(AppDbContext context)
    {
        _context = context;
    }

    #region ThucDon

    public async Task<(IReadOnlyList<ThucDon> Items, int TotalCount)> GetMenusPagedAsync(
        string? keyword, int? nhaHangId, bool? status, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ThucDons.AsNoTracking();

        if (nhaHangId.HasValue)
        {
            query = query.Where(t => t.NhaHangId == nhaHangId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(t => t.TenThucDon.Contains(keyword));
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.TrangThai == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.NgayTao)
            .ThenBy(t => t.ThucDonId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<ThucDon?> GetMenuByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _context.ThucDons.FirstOrDefaultAsync(t => t.ThucDonId == id, cancellationToken);

    public async Task<ThucDon?> GetMenuByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.ThucDons.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.ThucDonId == id, cancellationToken);

    public async Task<bool> MenuHasFoodsAsync(int thucDonId, CancellationToken cancellationToken = default)
        => await _context.MonAns.AnyAsync(m => m.ThucDonId == thucDonId, cancellationToken);

    public async Task AddMenuAsync(ThucDon entity, CancellationToken cancellationToken = default)
    {
        await _context.ThucDons.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateMenuAsync(ThucDon entity, CancellationToken cancellationToken = default)
    {
        _context.ThucDons.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region DanhMucMonAn

    public async Task<(IReadOnlyList<DanhMucMonAn> Items, int TotalCount)> GetCategoriesPagedAsync(
        string? keyword, int? nhaHangId, bool? status, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DanhMucMonAns.AsNoTracking();

        if (nhaHangId.HasValue)
        {
            query = query.Where(c => c.NhaHangId == nhaHangId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(c => c.TenDanhMuc.Contains(keyword));
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.TrangThai == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.NgayTao)
            .ThenBy(c => c.DanhMucMonAnId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<DanhMucMonAn?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _context.DanhMucMonAns.FirstOrDefaultAsync(c => c.DanhMucMonAnId == id, cancellationToken);

    public async Task<DanhMucMonAn?> GetCategoryByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.DanhMucMonAns.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.DanhMucMonAnId == id, cancellationToken);

    public async Task<bool> CategoryNameExistsAsync(
        int nhaHangId, string tenDanhMuc, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.DanhMucMonAns
            .IgnoreQueryFilters()
            .Where(c => c.NhaHangId == nhaHangId && c.TenDanhMuc == tenDanhMuc);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.DanhMucMonAnId != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> CategoryNameExistsActiveAsync(
        int nhaHangId, string tenDanhMuc, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.DanhMucMonAns
            .Where(c => c.NhaHangId == nhaHangId && c.TenDanhMuc == tenDanhMuc);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.DanhMucMonAnId != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> CategoryHasFoodsAsync(int danhMucMonAnId, CancellationToken cancellationToken = default)
        => await _context.MonAns.AnyAsync(m => m.DanhMucMonAnId == danhMucMonAnId, cancellationToken);

    public async Task AddCategoryAsync(DanhMucMonAn entity, CancellationToken cancellationToken = default)
    {
        await _context.DanhMucMonAns.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCategoryAsync(DanhMucMonAn entity, CancellationToken cancellationToken = default)
    {
        _context.DanhMucMonAns.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region MonAn

    public async Task<(IReadOnlyList<MonAn> Items, int TotalCount)> GetFoodsPagedAsync(
        string? keyword, int? nhaHangId, int? thucDonId, int? danhMucMonAnId, bool? status, bool onlyActivePublic,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.MonAns
            .AsNoTracking()
            .Include(m => m.ThucDon)
                .ThenInclude(t => t.NhaHang)
            .Include(m => m.DanhMucMonAn)
            .AsQueryable();

        if (nhaHangId.HasValue)
        {
            query = query.Where(m => m.ThucDon.NhaHangId == nhaHangId.Value);
        }

        if (thucDonId.HasValue)
        {
            query = query.Where(m => m.ThucDonId == thucDonId.Value);
        }

        if (danhMucMonAnId.HasValue)
        {
            query = query.Where(m => m.DanhMucMonAnId == danhMucMonAnId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(m => m.TenMonAn.Contains(keyword));
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.TrangThai == status.Value);
        }

        if (onlyActivePublic)
        {
            query = query.Where(m =>
                m.TrangThai &&
                m.ThucDon.TrangThai &&
                m.DanhMucMonAn.TrangThai &&
                m.ThucDon.NhaHang.TrangThai);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(m => m.NgayTao)
            .ThenBy(m => m.MonAnId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<MonAn?> GetFoodByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await _context.MonAns
            .Include(m => m.ThucDon)
                .ThenInclude(t => t.NhaHang)
            .Include(m => m.DanhMucMonAn)
            .FirstOrDefaultAsync(m => m.MonAnId == id, cancellationToken);

    public async Task<MonAn?> GetFoodByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default)
        => await _context.MonAns
            .IgnoreQueryFilters()
            .Include(m => m.ThucDon)
            .Include(m => m.DanhMucMonAn)
            .FirstOrDefaultAsync(m => m.MonAnId == id, cancellationToken);

    public async Task AddFoodAsync(MonAn entity, CancellationToken cancellationToken = default)
    {
        await _context.MonAns.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateFoodAsync(MonAn entity, CancellationToken cancellationToken = default)
    {
        _context.MonAns.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    #endregion
}
