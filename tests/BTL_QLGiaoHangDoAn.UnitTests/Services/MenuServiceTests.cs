using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class MenuServiceTests
{
    private readonly Mock<IMenuRepository> _menuRepo = new();
    private readonly Mock<IRestaurantRepository> _restRepo = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly MenuService _sut;

    public MenuServiceTests()
    {
        _sut = new MenuService(_menuRepo.Object, _restRepo.Object, _cache.Object);
    }

    [Fact]
    public async Task CreateFoodAsync_ZeroOrNegativePrice_Returns400()
    {
        var res = await _sut.CreateFoodAsync(new CreateFoodRequest
        {
            ThucDonId = 1, DanhMucMonAnId = 1, TenMonAn = "Com", DonGia = 0
        }, currentUserId: 1, isAdmin: true);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CreateFoodAsync_CrossRestaurantMenuAndCategory_Returns400()
    {
        _menuRepo.Setup(m => m.GetMenuByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ThucDon { ThucDonId = 1, NhaHangId = 1 });
        _menuRepo.Setup(m => m.GetCategoryByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DanhMucMonAn { DanhMucMonAnId = 2, NhaHangId = 2 });

        var res = await _sut.CreateFoodAsync(new CreateFoodRequest
        {
            ThucDonId = 1, DanhMucMonAnId = 2, TenMonAn = "Pho", DonGia = 40000
        }, currentUserId: 1, isAdmin: true);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task DeleteCategoryAsync_WhenCategoryHasFoods_Returns400()
    {
        _menuRepo.Setup(m => m.GetCategoryByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DanhMucMonAn { DanhMucMonAnId = 5, NhaHangId = 1 });
        _menuRepo.Setup(m => m.CategoryHasFoodsAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var res = await _sut.DeleteCategoryAsync(5, currentUserId: 1, isAdmin: true);

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task DeleteFoodAsync_OtherRestaurant_Returns403()
    {
        _menuRepo.Setup(m => m.GetFoodByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MonAn { MonAnId = 10, ThucDon = new ThucDon { NhaHangId = 1 } });
        _restRepo.Setup(r => r.GetByOwnerUserIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NhaHang { NhaHangId = 2, NguoiDungId = 20 });

        var res = await _sut.DeleteFoodAsync(10, currentUserId: 20, isAdmin: false);

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task GetFoodByIdAsync_CustomerViewingInactiveFood_Returns403()
    {
        _menuRepo.Setup(m => m.GetFoodByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MonAn
            {
                MonAnId = 10,
                TrangThai = false,
                ThucDon = new ThucDon { NhaHangId = 1, TrangThai = true, NhaHang = new NhaHang { TrangThai = true } },
                DanhMucMonAn = new DanhMucMonAn { TrangThai = true }
            });

        var res = await _sut.GetFoodByIdAsync(10, currentUserId: 50, role: AppRoles.Customer);

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }
}
