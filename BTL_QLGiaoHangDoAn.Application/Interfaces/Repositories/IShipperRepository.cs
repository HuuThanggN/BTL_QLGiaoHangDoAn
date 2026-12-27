using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IShipperRepository
{
    Task<(IReadOnlyList<NguoiGiaoHang> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        bool? trangThaiHoatDong,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<NguoiGiaoHang?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<NguoiGiaoHang?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasActiveDeliveriesAsync(int nguoiGiaoHangId, CancellationToken cancellationToken = default);
    Task<bool> IsOwnerUserActiveAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task UpdateAsync(NguoiGiaoHang shipper, CancellationToken cancellationToken = default);
}
