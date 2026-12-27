using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class SoftDeleteRestoreTests
{
    [Fact]
    public async Task Shipper_SoftDelete_WhenHasActiveDeliveries_ShouldReturn400AndNotLog()
    {
        var repoMock = new Mock<IShipperRepository>();
        var auditMock = new Mock<IAuditLogService>();
        var cacheMock = new Mock<ICacheService>();

        var shipper = new NguoiGiaoHang { NguoiGiaoHangId = 1, NguoiDungId = 10, TrangThaiHoatDong = true, IsDeleted = false };
        repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(shipper);
        repoMock.Setup(r => r.HasActiveDeliveriesAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new ShipperService(repoMock.Object, auditMock.Object, cacheMock.Object);
        var result = await service.SoftDeleteShipperAsync(1, adminUserId: 1, isAdmin: true);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.False(shipper.IsDeleted);
        repoMock.Verify(r => r.UpdateAsync(It.IsAny<NguoiGiaoHang>(), It.IsAny<CancellationToken>()), Times.Never);
        auditMock.Verify(a => a.LogDataChangeAsync(
            It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<object?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Shipper_SoftDeleteAndRestore_ShouldPreserveInactiveStatusAndLogAdminUserId()
    {
        var repoMock = new Mock<IShipperRepository>();
        var auditMock = new Mock<IAuditLogService>();
        var cacheMock = new Mock<ICacheService>();

        var shipper = new NguoiGiaoHang
        {
            NguoiGiaoHangId = 2,
            NguoiDungId = 20,
            BienSoXe = "59X1-99999",
            TrangThaiHoatDong = true,
            IsDeleted = false,
            NguoiDung = new NguoiDung { NguoiDungId = 20, HoTen = "Shipper B", Email = "sb@test.vn", TrangThai = true }
        };
        repoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(shipper);
        repoMock.Setup(r => r.HasActiveDeliveriesAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repoMock.Setup(r => r.GetByIdIncludingDeletedAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(shipper);
        repoMock.Setup(r => r.IsOwnerUserActiveAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new ShipperService(repoMock.Object, auditMock.Object, cacheMock.Object);

        // Soft Delete
        var delResult = await service.SoftDeleteShipperAsync(2, adminUserId: 99, isAdmin: true);
        Assert.True(delResult.Success);
        Assert.True(shipper.IsDeleted);
        Assert.NotNull(shipper.DeletedAt);
        Assert.False(shipper.TrangThaiHoatDong);

        // Restore -> phải giữ TrangThaiHoatDong = false
        var restoreResult = await service.RestoreShipperAsync(2, adminUserId: 99, isAdmin: true);
        Assert.True(restoreResult.Success);
        Assert.False(shipper.IsDeleted);
        Assert.Null(shipper.DeletedAt);
        Assert.False(shipper.TrangThaiHoatDong);
        Assert.False(restoreResult.Data!.TrangThaiHoatDong);

        auditMock.Verify(a => a.LogDataChangeAsync(
            99, "XOA_MEM_SHIPPER", "NguoiGiaoHang", "2", It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
        auditMock.Verify(a => a.LogDataChangeAsync(
            99, "KHOI_PHUC_SHIPPER", "NguoiGiaoHang", "2", It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Shipper_ServiceChecksAdminRole_ShouldReturn403ForNonAdmin()
    {
        var service = new ShipperService(
            new Mock<IShipperRepository>().Object,
            new Mock<IAuditLogService>().Object,
            new Mock<ICacheService>().Object);

        var res = await service.SoftDeleteShipperAsync(1, adminUserId: 5, isAdmin: false);
        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task Restaurant_SoftDelete_WhenHasActiveOrders_ShouldReturn400AndNotLog()
    {
        var restRepoMock = new Mock<IRestaurantRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var auditMock = new Mock<IAuditLogService>();
        var currentUserMock = new Mock<ICurrentUserService>();
        var cacheMock = new Mock<ICacheService>();

        var restaurant = new NhaHang { NhaHangId = 10, TenNhaHang = "Quan A", TrangThai = true, IsDeleted = false };
        restRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(restaurant);
        restRepoMock.Setup(r => r.HasActiveOrdersAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new RestaurantService(restRepoMock.Object, userRepoMock.Object, auditMock.Object, currentUserMock.Object, cacheMock.Object);
        var result = await service.SoftDeleteRestaurantAsync(10);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.False(restaurant.IsDeleted);
        restRepoMock.Verify(r => r.UpdateAsync(It.IsAny<NhaHang>(), It.IsAny<CancellationToken>()), Times.Never);
        auditMock.Verify(a => a.LogDataChangeAsync(
            It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<object?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MenuService_RestoreCategory_WhenParentRestaurantDeleted_ShouldReturn400()
    {
        var menuRepoMock = new Mock<IMenuRepository>();
        var restRepoMock = new Mock<IRestaurantRepository>();
        var cacheMock = new Mock<ICacheService>();
        var auditMock = new Mock<IAuditLogService>();

        var deletedCat = new DanhMucMonAn { DanhMucMonAnId = 5, NhaHangId = 10, TenDanhMuc = "Mon Chinh", TrangThai = false, IsDeleted = true, DeletedAt = DateTime.UtcNow };
        menuRepoMock.Setup(r => r.GetCategoryByIdIncludingDeletedAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(deletedCat);
        restRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync((NhaHang?)null);

        var service = new MenuService(menuRepoMock.Object, restRepoMock.Object, cacheMock.Object, auditMock.Object);
        var result = await service.RestoreCategoryAsync(5, adminUserId: 1, isAdmin: true);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.True(deletedCat.IsDeleted);
    }

    [Fact]
    public async Task MenuService_RestoreFood_WhenValid_ShouldKeepOriginalTrangThaiAndLogAdminId()
    {
        var menuRepoMock = new Mock<IMenuRepository>();
        var restRepoMock = new Mock<IRestaurantRepository>();
        var cacheMock = new Mock<ICacheService>();
        var auditMock = new Mock<IAuditLogService>();

        var parentMenu = new ThucDon { ThucDonId = 1, NhaHangId = 10, TenThucDon = "Menu", IsDeleted = false };
        var parentCat = new DanhMucMonAn { DanhMucMonAnId = 2, NhaHangId = 10, TenDanhMuc = "Cat", IsDeleted = false };
        var deletedFood = new MonAn { MonAnId = 3, ThucDonId = 1, DanhMucMonAnId = 2, TenMonAn = "Bun Cha", DonGia = 45000m, TrangThai = false, IsDeleted = true, DeletedAt = DateTime.UtcNow };

        menuRepoMock.Setup(r => r.GetFoodByIdIncludingDeletedAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(deletedFood);
        menuRepoMock.Setup(r => r.GetMenuByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(parentMenu);
        menuRepoMock.Setup(r => r.GetCategoryByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(parentCat);

        var service = new MenuService(menuRepoMock.Object, restRepoMock.Object, cacheMock.Object, auditMock.Object);
        var result = await service.RestoreFoodAsync(3, adminUserId: 77, isAdmin: true);

        Assert.True(result.Success);
        Assert.False(deletedFood.IsDeleted);
        Assert.Null(deletedFood.DeletedAt);
        Assert.False(deletedFood.TrangThai); // Không tự động đổi TrangThai
        auditMock.Verify(a => a.LogDataChangeAsync(
            77, "KHOI_PHUC_MON_AN", "MonAn", "3", It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MenuService_RestoreMenu_ShouldLogAdminUserIdNotNull()
    {
        var menuRepoMock = new Mock<IMenuRepository>();
        var restRepoMock = new Mock<IRestaurantRepository>();
        var cacheMock = new Mock<ICacheService>();
        var auditMock = new Mock<IAuditLogService>();

        var deletedMenu = new ThucDon { ThucDonId = 4, NhaHangId = 10, TenThucDon = "Menu Cu", TrangThai = false, IsDeleted = true, DeletedAt = DateTime.UtcNow };
        menuRepoMock.Setup(r => r.GetMenuByIdIncludingDeletedAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(deletedMenu);
        restRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(new NhaHang { NhaHangId = 10, IsDeleted = false });

        var service = new MenuService(menuRepoMock.Object, restRepoMock.Object, cacheMock.Object, auditMock.Object);
        var result = await service.RestoreMenuAsync(4, adminUserId: 88, isAdmin: true);

        Assert.True(result.Success);
        Assert.False(deletedMenu.IsDeleted);
        Assert.False(deletedMenu.TrangThai);
        auditMock.Verify(a => a.LogDataChangeAsync(
            88, "KHOI_PHUC_THUC_DON", "ThucDon", "4", It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
