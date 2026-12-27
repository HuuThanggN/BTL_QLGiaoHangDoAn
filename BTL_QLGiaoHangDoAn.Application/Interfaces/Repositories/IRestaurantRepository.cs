using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IRestaurantRepository
{
    Task<(IReadOnlyList<NhaHang> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        bool? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<NhaHang?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<NhaHang?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task<NhaHang?> GetByOwnerUserIdAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task<bool> OwnerHasRestaurantAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveOrdersAsync(int nhaHangId, CancellationToken cancellationToken = default);
    Task AddAsync(NhaHang nhaHang, CancellationToken cancellationToken = default);
    Task UpdateAsync(NhaHang nhaHang, CancellationToken cancellationToken = default);
}
