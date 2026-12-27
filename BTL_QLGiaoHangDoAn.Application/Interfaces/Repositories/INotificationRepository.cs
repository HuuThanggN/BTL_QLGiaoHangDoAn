using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface INotificationRepository
{
    Task<(IReadOnlyList<ThongBao> Items, int TotalCount)> GetPagedByUserAsync(
        int nguoiDungId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task<ThongBao?> GetByIdAsync(int thongBaoId, CancellationToken cancellationToken = default);
    Task<ThongBao> AddAsync(ThongBao entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(ThongBao entity, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    Task DeleteAsync(ThongBao entity, CancellationToken cancellationToken = default);
}
