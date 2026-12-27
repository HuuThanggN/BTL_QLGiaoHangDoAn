using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IDeliveryRepository
{
    Task<(IReadOnlyList<GiaoHang> Items, int TotalCount)> GetPagedAsync(
        string? status,
        int? donHangId,
        int? nguoiGiaoHangId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<GiaoHang?> GetByIdWithDetailsAsync(int giaoHangId, CancellationToken cancellationToken = default);
    Task<NguoiGiaoHang?> GetShipperByIdWithUserAsync(int nguoiGiaoHangId, CancellationToken cancellationToken = default);
    Task<NguoiGiaoHang?> GetShipperByUserIdWithUserAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveDeliveryForOrderAsync(int donHangId, CancellationToken cancellationToken = default);

    Task UpdateDeliveryAsync(GiaoHang giaoHang, CancellationToken cancellationToken = default);

    Task<GiaoHang> CreateReassignedDeliveryAsync(
        GiaoHang newDelivery,
        CancellationToken cancellationToken = default);

    Task UpdateDeliveryAndOrderStatusAsync(
        GiaoHang giaoHang,
        DonHang donHang,
        CancellationToken cancellationToken = default);

    Task AddLocationAsync(LichSuViTriGiaoHang location, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LichSuViTriGiaoHang>> GetLocationsByDeliveryIdAsync(
        int giaoHangId,
        CancellationToken cancellationToken = default);

    Task<LichSuViTriGiaoHang?> GetLatestLocationByDeliveryIdAsync(
        int giaoHangId,
        CancellationToken cancellationToken = default);
}
