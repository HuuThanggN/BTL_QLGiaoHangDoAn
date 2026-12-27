using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class RestaurantServiceTests
{
    private readonly Mock<IRestaurantRepository> _restRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IAuditLogService> _audit = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly RestaurantService _sut;

    public RestaurantServiceTests()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(1);
        _sut = new RestaurantService(_restRepo.Object, _userRepo.Object, _audit.Object, _currentUser.Object, _cache.Object);
    }

    [Fact]
    public async Task CreateRestaurantAsync_InvalidOperatingHours_Returns400()
    {
        var res = await _sut.CreateRestaurantAsync(new CreateRestaurantRequest
        {
            NguoiDungId = 10, TenNhaHang = "Quan A", DiaChi = "HN",
            GioMoCua = new TimeOnly(22, 0), GioDongCua = new TimeOnly(8, 0)
        });

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CreateRestaurantAsync_NonRestaurantRole_Returns400()
    {
        _userRepo.Setup(u => u.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NguoiDung { NguoiDungId = 10, VaiTro = AppRoles.Customer });

        var res = await _sut.CreateRestaurantAsync(new CreateRestaurantRequest
        {
            NguoiDungId = 10, TenNhaHang = "Quan A", DiaChi = "HN"
        });

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CreateRestaurantAsync_OwnerAlreadyHasRestaurant_Returns409()
    {
        _userRepo.Setup(u => u.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NguoiDung { NguoiDungId = 10, VaiTro = AppRoles.Restaurant });
        _restRepo.Setup(r => r.OwnerHasRestaurantAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var res = await _sut.CreateRestaurantAsync(new CreateRestaurantRequest
        {
            NguoiDungId = 10, TenNhaHang = "Quan B", DiaChi = "HN"
        });

        Assert.False(res.Success);
        Assert.Equal(409, res.StatusCode);
    }

    [Fact]
    public async Task UpdateRestaurantAsync_OtherRestaurantOwner_Returns403()
    {
        _restRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NhaHang { NhaHangId = 1, NguoiDungId = 10, TenNhaHang = "Q1", DiaChi = "HN" });

        var res = await _sut.UpdateRestaurantAsync(1, new UpdateRestaurantRequest { TenNhaHang = "Hack", DiaChi = "HN" }, currentUserId: 99, isAdmin: false);

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task GetRestaurantByIdAsync_CustomerViewingInactive_Returns403()
    {
        _restRepo.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NhaHang { NhaHangId = 2, TrangThai = false, TenNhaHang = "Closed" });

        var res = await _sut.GetRestaurantByIdAsync(2, isAdmin: false);

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task GetRestaurantsAsync_CustomerCacheHit_SkipsRepository()
    {
        var cached = new PagedResult<RestaurantDetailDto> { TotalCount = 1, Page = 1, PageSize = 10 };
        _cache.Setup(c => c.GetAsync<PagedResult<RestaurantDetailDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        var res = await _sut.GetRestaurantsAsync(new RestaurantQueryParameters(), isAdmin: false);

        Assert.True(res.Success);
        Assert.Equal(1, res.Data!.TotalCount);
        _restRepo.Verify(r => r.GetPagedAsync(It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
