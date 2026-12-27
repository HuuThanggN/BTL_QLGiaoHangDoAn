using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Auth;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using BTL_QLGiaoHangDoAn.Infrastructure.Auth;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.Options;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class AuthServiceTests
{
    private readonly Mock<IAuthRepository> _repo = new();
    private readonly Mock<IPasswordService> _password = new();
    private readonly Mock<ITokenService> _token = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_repo.Object, _password.Object, _token.Object);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesCustomerWithHashedPassword()
    {
        _repo.Setup(r => r.EmailExistsAsync("cust@test.local", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _password.Setup(p => p.HashPassword("Pass@123")).Returns("HASHED_PW");

        var res = await _sut.RegisterAsync(new RegisterRequest
        {
            HoTen = "Nguyen Van A",
            Email = "  CUST@test.local ",
            MatKhau = "Pass@123"
        });

        Assert.True(res.Success);
        Assert.Equal(201, res.StatusCode);
        Assert.Equal(AppRoles.Customer, res.Data!.VaiTro);
        Assert.Equal("cust@test.local", res.Data.Email);
        _repo.Verify(r => r.AddUserAsync(It.Is<NguoiDung>(u => u.MatKhau == "HASHED_PW" && u.VaiTro == AppRoles.Customer), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_Returns409()
    {
        _repo.Setup(r => r.EmailExistsAsync("dup@test.local", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var res = await _sut.RegisterAsync(new RegisterRequest { HoTen = "A", Email = "dup@test.local", MatKhau = "Pass@123" });

        Assert.False(res.Success);
        Assert.Equal(409, res.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_Returns401()
    {
        var user = new NguoiDung { NguoiDungId = 1, Email = "a@b.c", MatKhau = "HASH", TrangThai = true, VaiTro = AppRoles.Customer };
        _repo.Setup(r => r.GetUserByEmailAsync("a@b.c", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _password.Setup(p => p.VerifyPassword("Wrong", "HASH")).Returns(false);

        var res = await _sut.LoginAsync(new LoginRequest { Email = "a@b.c", MatKhau = "Wrong" }, "127.0.0.1", "Test");

        Assert.False(res.Success);
        Assert.Equal(401, res.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_LockedAccount_Returns403()
    {
        var user = new NguoiDung { NguoiDungId = 1, Email = "a@b.c", MatKhau = "HASH", TrangThai = false, VaiTro = AppRoles.Customer };
        _repo.Setup(r => r.GetUserByEmailAsync("a@b.c", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _password.Setup(p => p.VerifyPassword("Pass@123", "HASH")).Returns(true);

        var res = await _sut.LoginAsync(new LoginRequest { Email = "a@b.c", MatKhau = "Pass@123" }, "127.0.0.1", "Test");

        Assert.False(res.Success);
        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokensAndSavesHashedRefreshToken()
    {
        var user = new NguoiDung { NguoiDungId = 5, HoTen = "Admin", Email = "a@b.c", MatKhau = "HASH", TrangThai = true, VaiTro = AppRoles.Admin };
        _repo.Setup(r => r.GetUserByEmailAsync("a@b.c", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _password.Setup(p => p.VerifyPassword("Pass@123", "HASH")).Returns(true);
        _token.Setup(t => t.GenerateAccessToken(user)).Returns(("JWT_ACCESS", DateTime.UtcNow.AddMinutes(15)));
        _token.Setup(t => t.GenerateRefreshToken()).Returns(("RAW_RT", "HASH_RT", DateTime.UtcNow.AddDays(7)));

        var res = await _sut.LoginAsync(new LoginRequest { Email = "a@b.c", MatKhau = "Pass@123" }, "127.0.0.1", "Agent");

        Assert.True(res.Success);
        Assert.Equal(200, res.StatusCode);
        Assert.Equal("JWT_ACCESS", res.Data!.AccessToken);
        Assert.Equal("RAW_RT", res.Data.RefreshToken);
        _repo.Verify(r => r.AddRefreshSessionAsync(It.Is<PhienLamMoi>(p => p.Token == "HASH_RT" && p.NguoiDungId == 5), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesAndReturnsNewTokens()
    {
        var user = new NguoiDung { NguoiDungId = 5, HoTen = "User", Email = "u@b.c", VaiTro = AppRoles.Customer, TrangThai = true };
        _token.Setup(t => t.HashRefreshToken("OLD_RT")).Returns("OLD_HASH");
        _token.Setup(t => t.GenerateRefreshToken()).Returns(("NEW_RT", "NEW_HASH", DateTime.UtcNow.AddDays(7)));
        _repo.Setup(r => r.RotateRefreshTokenAsync("OLD_HASH", "NEW_HASH", It.IsAny<DateTime>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, 200, "OK", user));
        _token.Setup(t => t.GenerateAccessToken(user)).Returns(("NEW_JWT", DateTime.UtcNow.AddMinutes(15)));

        var res = await _sut.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "OLD_RT" }, "127.0.0.1", "Agent");

        Assert.True(res.Success);
        Assert.Equal("NEW_JWT", res.Data!.AccessToken);
        Assert.Equal("NEW_RT", res.Data.RefreshToken);
    }

    [Fact]
    public async Task LogoutAsync_InvalidToken_Returns401()
    {
        _token.Setup(t => t.HashRefreshToken("BAD")).Returns("BAD_HASH");
        _repo.Setup(r => r.RevokeRefreshTokenAsync("BAD_HASH", It.IsAny<CancellationToken>())).ReturnsAsync((false, false));

        var res = await _sut.LogoutAsync(new LogoutRequest { RefreshToken = "BAD" });

        Assert.False(res.Success);
        Assert.Equal(401, res.StatusCode);
    }

    [Fact]
    public void PasswordHasherHelper_HashAndVerify_WorksCorrectly()
    {
        var hash = PasswordHasherHelper.HashPassword("MySecret@123");
        Assert.NotEqual("MySecret@123", hash);
        Assert.True(PasswordHasherHelper.VerifyPassword("MySecret@123", hash));
        Assert.False(PasswordHasherHelper.VerifyPassword("WrongPass", hash));
    }

    [Fact]
    public void TokenService_GeneratesValidJwtAndRefreshToken()
    {
        var settings = Options.Create(new JwtSettings
        {
            SecretKey = "SuperSecretUnitTestKey_AtLeast32CharsLong_123456!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        });
        var tokenService = new TokenService(settings);
        var user = new NguoiDung { NguoiDungId = 10, HoTen = "Test", Email = "t@t.com", VaiTro = AppRoles.Admin };

        var (jwt, exp) = tokenService.GenerateAccessToken(user);
        var (raw, hashed, rExp) = tokenService.GenerateRefreshToken();

        Assert.False(string.IsNullOrWhiteSpace(jwt));
        Assert.True(exp > DateTime.UtcNow);
        Assert.NotEqual(raw, hashed);
        Assert.Equal(hashed, tokenService.HashRefreshToken(raw));
        Assert.True(rExp > DateTime.UtcNow.AddDays(6));
    }
}
