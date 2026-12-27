using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface INotificationService
{
    Task<ServiceResult<PagedResult<NotificationDto>>> GetMyNotificationsAsync(
        NotificationQueryParameters query,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UnreadCountDto>> GetUnreadCountAsync(
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<NotificationDto>> MarkAsReadAsync(
        int thongBaoId,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> MarkAllAsReadAsync(
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteNotificationAsync(
        int thongBaoId,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task EnqueueNotificationAsync(
        int nguoiDungId,
        string tieuDe,
        string noiDung,
        string? loaiThongBao,
        CancellationToken cancellationToken = default);
}
