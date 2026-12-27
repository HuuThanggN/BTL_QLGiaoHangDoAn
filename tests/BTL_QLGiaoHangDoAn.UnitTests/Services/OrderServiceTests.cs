using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Orders;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepo = new();
    private readonly Mock<IRestaurantRepository> _restRepo = new();
    private readonly Mock<INotificationService> _notif = new();
    private readonly OrderService _sut;

    public OrderServiceTests()
    {
        _sut = new OrderService(_orderRepo.Object, _restRepo.Object, _notif.Object);
    }

    [Fact]
    public async Task CreateOrderAsync_ValidItems_CalculatesTotalsAndCreatesUnpaidInvoice()
    {
        var restaurant = new NhaHang { NhaHangId = 1, NguoiDungId = 10, TenNhaHang = "Quan 1", TrangThai = true };
        var food = new MonAn
        {
            MonAnId = 100, TenMonAn = "Pho Bo", DonGia = 45000m, TrangThai = true,
            ThucDon = new ThucDon { NhaHangId = 1, TrangThai = true, IsDeleted = false },
            DanhMucMonAn = new DanhMucMonAn { NhaHangId = 1, TrangThai = true, IsDeleted = false }
        };

        _restRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(restaurant);
        _orderRepo.Setup(o => o.GetFoodsForOrderAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MonAn> { food });
        _orderRepo.Setup(o => o.CreateOrderWithItemsAsync(It.IsAny<DonHang>(), It.IsAny<IEnumerable<ChiTietDonHang>>(), It.IsAny<HoaDon>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DonHang d, IEnumerable<ChiTietDonHang> items, HoaDon inv, CancellationToken _) =>
            {
                d.DonHangId = 999;
                d.ChiTietDonHangs = items.ToList();
                d.HoaDon = inv;
                return d;
            });

        var res = await _sut.CreateOrderAsync(new CreateOrderRequest
        {
            NhaHangId = 1, DiaChiGiaoHang = "HN", TenNguoiNhan = "A", SoDienThoaiNhan = "0900",
            PhuongThucThanhToan = "COD",
            Items = [new CreateOrderItemRequest { MonAnId = 100, SoLuong = 2 }]
        }, customerUserId: 50);

        Assert.True(res.Success);
        Assert.Equal(201, res.StatusCode);
        Assert.Equal(90000m, res.Data!.TongTienMonAn);
        Assert.Equal(OrderDefaults.DefaultShippingFee, res.Data.PhiGiaoHang);
        Assert.Equal(90000m + OrderDefaults.DefaultShippingFee, res.Data.TongTien);
        Assert.Equal(OrderStatuses.Pending, res.Data.TrangThaiDonHang);
        Assert.Equal("Pho Bo", res.Data.Items[0].TenMonAn);
        Assert.Equal(45000m, res.Data.Items[0].DonGia);
    }

    [Fact]
    public async Task CreateOrderAsync_ZeroQuantity_Returns400()
    {
        var res = await _sut.CreateOrderAsync(new CreateOrderRequest
        {
            NhaHangId = 1, DiaChiGiaoHang = "HN", TenNguoiNhan = "A", SoDienThoaiNhan = "0900",
            Items = [new CreateOrderItemRequest { MonAnId = 1, SoLuong = 0 }]
        }, customerUserId: 50);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CancelOrderAsync_OtherCustomer_Returns403()
    {
        _orderRepo.Setup(o => o.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DonHang { DonHangId = 1, NguoiDungId = 50, TrangThaiDonHang = OrderStatuses.Pending });

        var res = await _sut.CancelOrderAsync(1, customerUserId: 99);

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task CancelOrderAsync_AlreadyConfirmed_Returns400()
    {
        _orderRepo.Setup(o => o.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DonHang { DonHangId = 1, NguoiDungId = 50, TrangThaiDonHang = OrderStatuses.Confirmed });

        var res = await _sut.CancelOrderAsync(1, customerUserId: 50);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task UpdateRestaurantOrderStatusAsync_InvalidJump_Returns400()
    {
        _restRepo.Setup(r => r.GetByOwnerUserIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NhaHang { NhaHangId = 1, NguoiDungId = 10 });
        _orderRepo.Setup(o => o.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DonHang { DonHangId = 1, NhaHangId = 1, TrangThaiDonHang = OrderStatuses.Confirmed });

        var res = await _sut.UpdateRestaurantOrderStatusAsync(1, new UpdateOrderStatusRequest { TrangThaiDonHang = OrderStatuses.Delivering }, restaurantUserId: 10);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task ConfirmOrderAsync_PendingOrder_CallsConfirmWithDeliveryAndNotifiesCustomer()
    {
        _restRepo.Setup(r => r.GetByOwnerUserIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NhaHang { NhaHangId = 1, NguoiDungId = 10 });
        _orderRepo.Setup(o => o.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DonHang { DonHangId = 1, NhaHangId = 1, NguoiDungId = 50, TrangThaiDonHang = OrderStatuses.Pending });

        var res = await _sut.ConfirmOrderAsync(1, restaurantUserId: 10);

        Assert.True(res.Success);
        Assert.Equal(OrderStatuses.Confirmed, res.Data!.TrangThaiDonHang);
        _orderRepo.Verify(o => o.ConfirmOrderWithDeliveryAsync(It.IsAny<DonHang>(), It.IsAny<CancellationToken>()), Times.Once);
        _notif.Verify(n => n.EnqueueNotificationAsync(50, It.IsAny<string>(), It.IsAny<string>(), "ORDER_CONFIRMED", It.IsAny<CancellationToken>()), Times.Once);
    }
}
