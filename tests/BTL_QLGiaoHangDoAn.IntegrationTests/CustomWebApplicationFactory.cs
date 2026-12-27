using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BTL_QLGiaoHangDoAn.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string DefaultPassword = "Password@123";
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAliveConnection;
    private readonly string _environmentName;

    public int AdminUserId { get; private set; }
    public int Restaurant1UserId { get; private set; }
    public int Restaurant2UserId { get; private set; }
    public int Shipper1UserId { get; private set; }
    public int Shipper2UserId { get; private set; }
    public int Customer1UserId { get; private set; }
    public int Customer2UserId { get; private set; }
    public int LockedCustomerUserId { get; private set; }

    public int Restaurant1Id { get; private set; }
    public int Restaurant2Id { get; private set; }
    public int Shipper1Id { get; private set; }
    public int Shipper2Id { get; private set; }
    public int Food1Id { get; private set; }
    public int Food2Id { get; private set; }
    public int Restaurant2FoodId { get; private set; }

    public CustomWebApplicationFactory() : this("Development") { }

    protected CustomWebApplicationFactory(string environmentName)
    {
        _environmentName = environmentName;
        _connectionString = $"Data Source=FoodDeliveryTest_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
        SeedIsolatedTestDatabase();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environmentName);

        builder.UseSetting("JwtSettings:SecretKey", "IntegrationTestSecretKey_Minimum32CharactersLong_2026!");
        builder.UseSetting("JwtSettings:Issuer", "BTL_QLGiaoHangDoAn.API");
        builder.UseSetting("JwtSettings:Audience", "BTL_QLGiaoHangDoAn.Client");
        builder.UseSetting("JwtSettings:AccessTokenExpirationMinutes", "15");
        builder.UseSetting("JwtSettings:RefreshTokenExpirationDays", "7");
        builder.UseSetting("RedisSettings:Enabled", "false");
        builder.UseSetting("RedisSettings:EnableSignalRBackplane", "false");
        builder.UseSetting("RateLimiting:GlobalPermitPerMinute", "10000");
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", "10000");
        builder.UseSetting("RateLimiting:ExportPermitPerMinute", "10000");
        builder.UseSetting("SeedSettings:DefaultPassword", DefaultPassword);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connectionString)
                .Options;
            services.AddSingleton(dbOptions);
            services.AddScoped<AppDbContext>(sp => new TestAppDbContext(sp.GetRequiredService<DbContextOptions<AppDbContext>>()));
        });
    }

    private void SeedIsolatedTestDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connectionString)
            .Options;

        using var db = new TestAppDbContext(options);
        db.Database.EnsureCreated();

        var passwordHash = PasswordHasherHelper.HashPassword(DefaultPassword);
        var now = DateTime.UtcNow;

        var admin = new NguoiDung { HoTen = "Admin Test", Email = "admin@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Admin, TrangThai = true, NgayTao = now };
        var rest1User = new NguoiDung { HoTen = "Rest 1", Email = "rest1@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Restaurant, TrangThai = true, NgayTao = now };
        var rest2User = new NguoiDung { HoTen = "Rest 2", Email = "rest2@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Restaurant, TrangThai = true, NgayTao = now };
        var ship1User = new NguoiDung { HoTen = "Shipper 1", Email = "shipper1@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Shipper, TrangThai = true, NgayTao = now };
        var ship2User = new NguoiDung { HoTen = "Shipper 2", Email = "shipper2@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Shipper, TrangThai = true, NgayTao = now };
        var cust1User = new NguoiDung { HoTen = "Customer 1", Email = "cust1@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Customer, TrangThai = true, NgayTao = now };
        var cust2User = new NguoiDung { HoTen = "Customer 2", Email = "cust2@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Customer, TrangThai = true, NgayTao = now };
        var lockedUser = new NguoiDung { HoTen = "Locked Customer", Email = "locked@test.local", MatKhau = passwordHash, VaiTro = AppRoles.Customer, TrangThai = false, NgayTao = now };

        db.NguoiDungs.AddRange(admin, rest1User, rest2User, ship1User, ship2User, cust1User, cust2User, lockedUser);
        db.SaveChanges();

        AdminUserId = admin.NguoiDungId;
        Restaurant1UserId = rest1User.NguoiDungId;
        Restaurant2UserId = rest2User.NguoiDungId;
        Shipper1UserId = ship1User.NguoiDungId;
        Shipper2UserId = ship2User.NguoiDungId;
        Customer1UserId = cust1User.NguoiDungId;
        Customer2UserId = cust2User.NguoiDungId;
        LockedCustomerUserId = lockedUser.NguoiDungId;

        var r1 = new NhaHang { NguoiDungId = rest1User.NguoiDungId, TenNhaHang = "Bep Viet 1", DiaChi = "123 Le Loi", TrangThai = true, GioMoCua = new TimeOnly(8, 0), GioDongCua = new TimeOnly(22, 0), NgayTao = now };
        var r2 = new NhaHang { NguoiDungId = rest2User.NguoiDungId, TenNhaHang = "Bep Viet 2", DiaChi = "456 Hai Ba Trung", TrangThai = true, GioMoCua = new TimeOnly(8, 0), GioDongCua = new TimeOnly(22, 0), NgayTao = now };
        db.NhaHangs.AddRange(r1, r2);

        var s1 = new NguoiGiaoHang { NguoiDungId = ship1User.NguoiDungId, BienSoXe = "59A1-11111", LoaiPhuongTien = "Xe may", TrangThaiHoatDong = true, NgayTao = now };
        var s2 = new NguoiGiaoHang { NguoiDungId = ship2User.NguoiDungId, BienSoXe = "59A1-22222", LoaiPhuongTien = "Xe may", TrangThaiHoatDong = true, NgayTao = now };
        db.NguoiGiaoHangs.AddRange(s1, s2);
        db.SaveChanges();

        Restaurant1Id = r1.NhaHangId;
        Restaurant2Id = r2.NhaHangId;
        Shipper1Id = s1.NguoiGiaoHangId;
        Shipper2Id = s2.NguoiGiaoHangId;

        var m1 = new ThucDon { NhaHangId = r1.NhaHangId, TenThucDon = "Menu Chinh 1", TrangThai = true, NgayTao = now };
        var m2 = new ThucDon { NhaHangId = r2.NhaHangId, TenThucDon = "Menu Chinh 2", TrangThai = true, NgayTao = now };
        db.ThucDons.AddRange(m1, m2);

        var c1 = new DanhMucMonAn { NhaHangId = r1.NhaHangId, TenDanhMuc = "Mon Chinh", NgayTao = now };
        var c2 = new DanhMucMonAn { NhaHangId = r2.NhaHangId, TenDanhMuc = "Mon Chinh 2", NgayTao = now };
        db.DanhMucMonAns.AddRange(c1, c2);
        db.SaveChanges();

        var f1 = new MonAn { ThucDonId = m1.ThucDonId, DanhMucMonAnId = c1.DanhMucMonAnId, TenMonAn = "Com Tam Suon", DonGia = 45000m, TrangThai = true, NgayTao = now };
        var f2 = new MonAn { ThucDonId = m1.ThucDonId, DanhMucMonAnId = c1.DanhMucMonAnId, TenMonAn = "Tra Da", DonGia = 10000m, TrangThai = true, NgayTao = now };
        var f3 = new MonAn { ThucDonId = m2.ThucDonId, DanhMucMonAnId = c2.DanhMucMonAnId, TenMonAn = "Pho Bo", DonGia = 55000m, TrangThai = true, NgayTao = now };
        db.MonAns.AddRange(f1, f2, f3);
        db.SaveChanges();

        Food1Id = f1.MonAnId;
        Food2Id = f2.MonAnId;
        Restaurant2FoodId = f3.MonAnId;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAliveConnection.Dispose();
        }
    }
}

internal sealed class TestAppDbContext : AppDbContext
{
    public TestAppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var colType = property.GetColumnType();
                if (colType is not null && colType.Contains("max", StringComparison.OrdinalIgnoreCase))
                {
                    property.SetColumnType("TEXT");
                }
            }
        }
    }
}
