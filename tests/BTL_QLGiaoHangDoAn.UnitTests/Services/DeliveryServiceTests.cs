using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Deliveries;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class DeliveryServiceTests
{
    private readonly Mock<IDeliveryRepository> _deliveryRepoMock = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IAuditLogService> _auditLogMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();

    private DeliveryService CreateService() => new(
        _deliveryRepoMock.Object,
        _userRepoMock.Object,
        _notificationMock.Object,
        _auditLogMock.Object,
        _currentUserMock.Object);

    private static NguoiGiaoHang CreateActiveShipper(int shipperId = 1, int userId = 30) => new()
    {
        NguoiGiaoHangId = shipperId,
        NguoiDungId = userId,
        BienSoXe = "59X1-12345",
        TrangThaiHoatDong = true,
        NguoiDung = new NguoiDung
        {
            NguoiDungId = userId,
            HoTen = "Shipper A",
            Email = "shipper@test.vn",
            VaiTro = AppRoles.Shipper,
            TrangThai = true
        }
    };

    private static GiaoHang CreateDelivery(
        int deliveryId = 1,
        string deliveryStatus = DeliveryStatuses.Pending,
        string orderStatus = OrderStatuses.Confirmed,
        NguoiGiaoHang? shipper = null) => new()
    {
        GiaoHangId = deliveryId,
        DonHangId = 100,
        NguoiGiaoHangId = shipper?.NguoiGiaoHangId,
        NguoiGiaoHang = shipper,
        TrangThaiGiaoHang = deliveryStatus,
        DonHang = new DonHang
        {
            DonHangId = 100,
            NguoiDungId = 50,
            NhaHangId = 10,
            TrangThaiDonHang = orderStatus,
            NhaHang = new NhaHang { NhaHangId = 10, NguoiDungId = 20, TenNhaHang = "Quan A" }
        }
    };

    [Fact]
    public async Task AssignShipperAsync_WhenPending_ShouldAssignAndAudit()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Pending);
        var shipper = CreateActiveShipper(1, 30);

        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);
        _deliveryRepoMock.Setup(r => r.GetShipperByIdWithUserAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(shipper);
        _currentUserMock.Setup(c => c.UserId).Returns(1);

        var service = CreateService();
        var result = await service.AssignShipperAsync(1, new AssignShipperRequest { NguoiGiaoHangId = 1 });

        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal(DeliveryStatuses.Assigned, result.Data!.TrangThaiGiaoHang);
        Assert.Equal(1, result.Data.NguoiGiaoHangId);
        _deliveryRepoMock.Verify(r => r.UpdateDeliveryAsync(delivery, It.IsAny<CancellationToken>()), Times.Once);
        _auditLogMock.Verify(a => a.LogDataChangeAsync(
            1, "PHAN_CONG_SHIPPER", "GiaoHang", "1", It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AssignShipperAsync_WhenRejected_ShouldCreateNewDeliveryAndPreserveOld()
    {
        var oldShipper = CreateActiveShipper(1, 30);
        var newShipper = CreateActiveShipper(2, 31);
        var oldDelivery = CreateDelivery(1, DeliveryStatuses.Rejected, OrderStatuses.Confirmed, oldShipper);
        oldDelivery.LyDoTuChoi = "Xe hong";

        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oldDelivery);
        _deliveryRepoMock.Setup(r => r.GetShipperByIdWithUserAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(newShipper);
        _deliveryRepoMock.Setup(r => r.HasActiveDeliveryForOrderAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _deliveryRepoMock.Setup(r => r.CreateReassignedDeliveryAsync(It.IsAny<GiaoHang>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GiaoHang g, CancellationToken _) => { g.GiaoHangId = 2; return g; });

        var service = CreateService();
        var result = await service.AssignShipperAsync(1, new AssignShipperRequest { NguoiGiaoHangId = 2 });

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);
        Assert.Equal(2, result.Data!.GiaoHangId);
        Assert.Equal(2, result.Data.NguoiGiaoHangId);
        Assert.Equal(DeliveryStatuses.Rejected, oldDelivery.TrangThaiGiaoHang);
        Assert.Equal("Xe hong", oldDelivery.LyDoTuChoi);
    }

    [Fact]
    public async Task AssignShipperAsync_WhenActiveDeliveryExists_ShouldReturn409()
    {
        var oldDelivery = CreateDelivery(1, DeliveryStatuses.Failed, OrderStatuses.Confirmed, CreateActiveShipper(1, 30));
        var newShipper = CreateActiveShipper(2, 31);

        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(oldDelivery);
        _deliveryRepoMock.Setup(r => r.GetShipperByIdWithUserAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(newShipper);
        _deliveryRepoMock.Setup(r => r.HasActiveDeliveryForOrderAsync(100, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = CreateService();
        var result = await service.AssignShipperAsync(1, new AssignShipperRequest { NguoiGiaoHangId = 2 });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task AssignShipperAsync_WithLockedShipper_ShouldReturn400()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Pending);
        var lockedShipper = CreateActiveShipper(1, 30);
        lockedShipper.NguoiDung.TrangThai = false;

        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);
        _deliveryRepoMock.Setup(r => r.GetShipperByIdWithUserAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(lockedShipper);

        var service = CreateService();
        var result = await service.AssignShipperAsync(1, new AssignShipperRequest { NguoiGiaoHangId = 1 });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task AcceptDeliveryAsync_ByOtherShipper_ShouldReturn403()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Assigned, OrderStatuses.Confirmed, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.AcceptDeliveryAsync(1, shipperUserId: 99);

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task RejectDeliveryAsync_WithEmptyReason_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.RejectDeliveryAsync(1, new RejectDeliveryRequest { LyDoTuChoi = "   " }, shipperUserId: 30);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task StartDeliveryAsync_FromPickedUp_ShouldSyncOrderToDelivering()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.PickedUp, OrderStatuses.ReadyForPickup, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.StartDeliveryAsync(1, shipperUserId: 30);

        Assert.True(result.Success);
        Assert.Equal(DeliveryStatuses.Delivering, delivery.TrangThaiGiaoHang);
        Assert.Equal(OrderStatuses.Delivering, delivery.DonHang.TrangThaiDonHang);
        _deliveryRepoMock.Verify(r => r.UpdateDeliveryAndOrderStatusAsync(delivery, delivery.DonHang, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteDeliveryAsync_FromAccepted_ShouldReturn400InvalidJump()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Accepted, OrderStatuses.Confirmed, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.CompleteDeliveryAsync(1, shipperUserId: 30);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CompleteDeliveryAsync_FromDelivering_ShouldSyncOrderToCompleted()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Delivering, OrderStatuses.Delivering, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.CompleteDeliveryAsync(1, shipperUserId: 30);

        Assert.True(result.Success);
        Assert.Equal(DeliveryStatuses.Delivered, delivery.TrangThaiGiaoHang);
        Assert.Equal(OrderStatuses.Completed, delivery.DonHang.TrangThaiDonHang);
        Assert.NotNull(delivery.ThoiGianGiaoThanhCong);
    }

    [Fact]
    public async Task AddLocationAsync_WithInvalidLatitude_ShouldReturn400()
    {
        var service = CreateService();
        var result = await service.AddLocationAsync(1, new AddDeliveryLocationRequest
        {
            ViDo = 95m,
            KinhDo = 106.7m
        }, shipperUserId: 30);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task AddLocationAsync_WhenDelivering_ShouldReturn201()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Delivering, OrderStatuses.Delivering, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.AddLocationAsync(1, new AddDeliveryLocationRequest
        {
            ViDo = 10.762622m,
            KinhDo = 106.660172m,
            DoChinhXac = 5
        }, shipperUserId: 30);

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);
        _deliveryRepoMock.Verify(r => r.AddLocationAsync(It.IsAny<LichSuViTriGiaoHang>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetLocationsAsync_ByOtherCustomer_ShouldReturn403()
    {
        var delivery = CreateDelivery(1, DeliveryStatuses.Delivering, OrderStatuses.Delivering, CreateActiveShipper(1, 30));
        _deliveryRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(delivery);

        var service = CreateService();
        var result = await service.GetLocationsAsync(1, currentUserId: 999, role: AppRoles.Customer);

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }
}
