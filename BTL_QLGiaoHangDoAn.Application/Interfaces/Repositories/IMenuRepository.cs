using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IMenuRepository
{
    // ThucDon
    Task<(IReadOnlyList<ThucDon> Items, int TotalCount)> GetMenusPagedAsync(
        string? keyword, int? nhaHangId, bool? status, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<ThucDon?> GetMenuByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ThucDon?> GetMenuByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> MenuHasFoodsAsync(int thucDonId, CancellationToken cancellationToken = default);
    Task AddMenuAsync(ThucDon entity, CancellationToken cancellationToken = default);
    Task UpdateMenuAsync(ThucDon entity, CancellationToken cancellationToken = default);

    // DanhMucMonAn
    Task<(IReadOnlyList<DanhMucMonAn> Items, int TotalCount)> GetCategoriesPagedAsync(
        string? keyword, int? nhaHangId, bool? status, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<DanhMucMonAn?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<DanhMucMonAn?> GetCategoryByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> CategoryNameExistsAsync(int nhaHangId, string tenDanhMuc, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> CategoryNameExistsActiveAsync(int nhaHangId, string tenDanhMuc, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> CategoryHasFoodsAsync(int danhMucMonAnId, CancellationToken cancellationToken = default);
    Task AddCategoryAsync(DanhMucMonAn entity, CancellationToken cancellationToken = default);
    Task UpdateCategoryAsync(DanhMucMonAn entity, CancellationToken cancellationToken = default);

    // MonAn
    Task<(IReadOnlyList<MonAn> Items, int TotalCount)> GetFoodsPagedAsync(
        string? keyword, int? nhaHangId, int? thucDonId, int? danhMucMonAnId, bool? status, bool onlyActivePublic, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<MonAn?> GetFoodByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<MonAn?> GetFoodByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task AddFoodAsync(MonAn entity, CancellationToken cancellationToken = default);
    Task UpdateFoodAsync(MonAn entity, CancellationToken cancellationToken = default);
}
