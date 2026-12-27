using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<IReadOnlyList<MonAn>> GetFoodsForOrderAsync(
        IEnumerable<int> monAnIds,
        CancellationToken cancellationToken = default);

    Task<DonHang> CreateOrderWithItemsAsync(
        DonHang donHang,
        IEnumerable<ChiTietDonHang> chiTietDonHangs,
        HoaDon hoaDon,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<DonHang> Items, int TotalCount)> GetPagedAsync(
        int? nguoiDungId,
        int? nhaHangId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<DonHang?> GetByIdWithDetailsAsync(
        int donHangId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        DonHang donHang,
        CancellationToken cancellationToken = default);

    Task ConfirmOrderWithDeliveryAsync(
        DonHang donHang,
        CancellationToken cancellationToken = default);
}
