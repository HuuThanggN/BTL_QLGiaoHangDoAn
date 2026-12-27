using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Users;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IPasswordService> _password = new();
    private readonly Mock<IAuditLogService> _audit = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(1);
        _sut = new UserService(_repo.Object, _password.Object, _audit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task CreateUserAsync_InvalidRole_Returns400()
    {
        var res = await _sut.CreateUserAsync(new AdminCreateUserRequest
        {
            HoTen = "Test", Email = "a@b.c", MatKhau = "123456", VaiTro = "InvalidRole"
        });

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CreateUserAsync_ValidAdminRequest_Returns201AndLogsAudit()
    {
        _repo.Setup(r => r.EmailExistsAsync("ship@test.local", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _password.Setup(p => p.HashPassword("123456")).Returns("HASHED");

        var res = await _sut.CreateUserAsync(new AdminCreateUserRequest
        {
            HoTen = "Shipper New", Email = "ship@test.local", MatKhau = "123456", VaiTro = "shipper"
        });

        Assert.True(res.Success);
        Assert.Equal(201, res.StatusCode);
        Assert.Equal(AppRoles.Shipper, res.Data!.VaiTro);
        _audit.Verify(a => a.LogDataChangeAsync(
            1, "TAO_TAI_KHOAN", "NguoiDung", It.IsAny<string>(), It.IsAny<string>(), null, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateUserStatusAsync_LockLastActiveAdmin_Returns400()
    {
        var admin = new NguoiDung { NguoiDungId = 1, Email = "admin@a.b", VaiTro = AppRoles.Admin, TrangThai = true };
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
        _repo.Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var res = await _sut.UpdateUserStatusAsync(1, new UpdateUserStatusRequest { TrangThai = false });

        Assert.False(res.Success);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task UpdateUserStatusAsync_LockCustomer_RevokesRefreshTokens()
    {
        var cust = new NguoiDung { NguoiDungId = 20, Email = "c@a.b", VaiTro = AppRoles.Customer, TrangThai = true };
        _repo.Setup(r => r.GetByIdAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(cust);

        var res = await _sut.UpdateUserStatusAsync(20, new UpdateUserStatusRequest { TrangThai = false });

        Assert.True(res.Success);
        Assert.False(res.Data!.TrangThai);
        _repo.Verify(r => r.RevokeActiveRefreshTokensAsync(20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SoftDeleteAndRestoreUserAsync_WorksProperly()
    {
        var cust = new NguoiDung { NguoiDungId = 25, Email = "c25@a.b", VaiTro = AppRoles.Customer, TrangThai = true, IsDeleted = false };
        _repo.Setup(r => r.GetByIdAsync(25, It.IsAny<CancellationToken>())).ReturnsAsync(cust);
        _repo.Setup(r => r.GetByIdIncludingDeletedAsync(25, It.IsAny<CancellationToken>())).ReturnsAsync(cust);

        var del = await _sut.SoftDeleteUserAsync(25);
        Assert.True(del.Success);
        Assert.True(cust.IsDeleted);
        Assert.NotNull(cust.DeletedAt);

        var restore = await _sut.RestoreUserAsync(25);
        Assert.True(restore.Success);
        Assert.False(cust.IsDeleted);
        Assert.Null(cust.DeletedAt);
    }
}
