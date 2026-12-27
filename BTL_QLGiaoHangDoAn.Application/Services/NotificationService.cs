using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationQueue _notificationQueue;

    public NotificationService(
        INotificationRepository notificationRepository,
        INotificationQueue notificationQueue)
    {
        _notificationRepository = notificationRepository;
        _notificationQueue = notificationQueue;
    }

    public async Task<ServiceResult<PagedResult<NotificationDto>>> GetMyNotificationsAsync(
        NotificationQueryParameters query,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch { < 1 => 10, > 100 => 100, _ => query.PageSize };

        var (items, totalCount) = await _notificationRepository.GetPagedByUserAsync(
            currentUserId, query.IsRead, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<NotificationDto>>.Ok(new PagedResult<NotificationDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách thông báo thành công.");
    }

    public async Task<ServiceResult<UnreadCountDto>> GetUnreadCountAsync(
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var count = await _notificationRepository.GetUnreadCountAsync(currentUserId, cancellationToken);
        return ServiceResult<UnreadCountDto>.Ok(
            new UnreadCountDto { UnreadCount = count },
            "Lấy số thông báo chưa đọc thành công.");
    }

    public async Task<ServiceResult<NotificationDto>> MarkAsReadAsync(
        int thongBaoId,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _notificationRepository.GetByIdAsync(thongBaoId, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<NotificationDto>.Fail("Không tìm thấy thông báo.", 404);
        }

        if (entity.NguoiDungId != currentUserId)
        {
            return ServiceResult<NotificationDto>.Fail("Bạn không có quyền thao tác thông báo của người khác.", 403);
        }

        if (!entity.DaDoc)
        {
            entity.DaDoc = true;
            await _notificationRepository.UpdateAsync(entity, cancellationToken);
        }

        return ServiceResult<NotificationDto>.Ok(MapToDto(entity), "Đánh dấu thông báo đã đọc thành công.");
    }

    public async Task<ServiceResult<int>> MarkAllAsReadAsync(
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var updatedCount = await _notificationRepository.MarkAllAsReadAsync(currentUserId, cancellationToken);
        return ServiceResult<int>.Ok(updatedCount, "Đã đánh dấu tất cả thông báo là đã đọc.");
    }

    public async Task<ServiceResult> DeleteNotificationAsync(
        int thongBaoId,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _notificationRepository.GetByIdAsync(thongBaoId, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Fail("Không tìm thấy thông báo.", 404);
        }

        if (entity.NguoiDungId != currentUserId)
        {
            return ServiceResult.Fail("Bạn không có quyền xóa thông báo của người khác.", 403);
        }

        await _notificationRepository.DeleteAsync(entity, cancellationToken);
        return ServiceResult.Ok("Xóa thông báo thành công.");
    }

    public async Task EnqueueNotificationAsync(
        int nguoiDungId,
        string tieuDe,
        string noiDung,
        string? loaiThongBao,
        CancellationToken cancellationToken = default)
    {
        if (nguoiDungId <= 0 || string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
        {
            return;
        }

        var message = new NotificationMessage
        {
            NguoiDungId = nguoiDungId,
            TieuDe = Truncate(tieuDe.Trim(), 200),
            NoiDung = Truncate(noiDung.Trim(), 1000),
            LoaiThongBao = string.IsNullOrWhiteSpace(loaiThongBao) ? null : Truncate(loaiThongBao.Trim(), 50),
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await _notificationQueue.EnqueueAsync(message, cancellationToken);
        }
        catch
        {
            // Không để lỗi hàng đợi thông báo làm ảnh hưởng nghiệp vụ chính.
        }
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static NotificationDto MapToDto(ThongBao entity) => new()
    {
        ThongBaoId = entity.ThongBaoId,
        TieuDe = entity.TieuDe,
        NoiDung = entity.NoiDung,
        LoaiThongBao = entity.LoaiThongBao,
        DaDoc = entity.DaDoc,
        NgayTao = entity.NgayTao
    };
}
