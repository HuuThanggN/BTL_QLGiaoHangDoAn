using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class NotificationServiceTests
{
    private readonly Mock<INotificationRepository> _repoMock = new();
    private readonly Mock<INotificationQueue> _queueMock = new();

    private NotificationService CreateService() => new(_repoMock.Object, _queueMock.Object);

    [Fact]
    public async Task GetMyNotificationsAsync_ShouldReturnPagedList()
    {
        var items = new List<ThongBao>
        {
            new() { ThongBaoId = 1, NguoiDungId = 10, TieuDe = "TB 1", NoiDung = "ND 1", DaDoc = false, NgayTao = DateTime.UtcNow }
        };
        _repoMock.Setup(r => r.GetPagedByUserAsync(10, null, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 1));

        var service = CreateService();
        var result = await service.GetMyNotificationsAsync(new NotificationQueryParameters { Page = 1, PageSize = 10 }, 10);

        Assert.True(result.Success);
        Assert.Single(result.Data!.Items);
        Assert.Equal(1, result.Data.TotalCount);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenOwnedByOtherUser_ShouldReturn403()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ThongBao { ThongBaoId = 1, NguoiDungId = 10, TieuDe = "TB", NoiDung = "ND", DaDoc = false });

        var service = CreateService();
        var result = await service.MarkAsReadAsync(1, currentUserId: 99);

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenOwner_ShouldUpdateDaDoc()
    {
        var entity = new ThongBao { ThongBaoId = 1, NguoiDungId = 10, TieuDe = "TB", NoiDung = "ND", DaDoc = false };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var service = CreateService();
        var result = await service.MarkAsReadAsync(1, currentUserId: 10);

        Assert.True(result.Success);
        Assert.True(entity.DaDoc);
        _repoMock.Verify(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteNotificationAsync_WhenOwnedByOtherUser_ShouldReturn403()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ThongBao { ThongBaoId = 1, NguoiDungId = 10, TieuDe = "TB", NoiDung = "ND" });

        var service = CreateService();
        var result = await service.DeleteNotificationAsync(1, currentUserId: 99);

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task EnqueueNotificationAsync_WhenQueueThrows_ShouldNotCrashCaller()
    {
        _queueMock.Setup(q => q.EnqueueAsync(It.IsAny<NotificationMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis down"));

        var service = CreateService();
        var exception = await Record.ExceptionAsync(() =>
            service.EnqueueNotificationAsync(10, "Tieu de", "Noi dung", "ORDER_CREATED"));

        Assert.Null(exception);
    }
}
