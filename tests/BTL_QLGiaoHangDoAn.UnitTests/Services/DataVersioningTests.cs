using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class DataVersioningTests
{
    [Fact]
    public async Task LogDataChangeAsync_WithNguoiDung_ShouldNeverContainPasswordOrNavigationProperties()
    {
        NhatKyHeThong? captured = null;
        var repoMock = new Mock<IAdminReportRepository>();
        repoMock.Setup(r => r.AddAuditLogAsync(It.IsAny<NhatKyHeThong>(), It.IsAny<CancellationToken>()))
            .Callback<NhatKyHeThong, CancellationToken>((log, _) => captured = log)
            .Returns(Task.CompletedTask);

        var oldUser = new NguoiDung
        {
            NguoiDungId = 10,
            HoTen = "Nguyen Van A",
            Email = "a@test.vn",
            MatKhau = "SUPER_SECRET_HASH_12345",
            VaiTro = AppRoles.Customer,
            TrangThai = true,
            PhienLamMois = [new PhienLamMoi { Token = "SECRET_REFRESH_TOKEN" }]
        };
        var newUser = new NguoiDung
        {
            NguoiDungId = 10,
            HoTen = "Nguyen Van A Updated",
            Email = "a@test.vn",
            MatKhau = "SUPER_SECRET_HASH_99999",
            VaiTro = AppRoles.Customer,
            TrangThai = false
        };

        var service = new AuditLogService(repoMock.Object);
        await service.LogDataChangeAsync(1, "CAP_NHAT_TAI_KHOAN", "NguoiDung", "10", "Cập nhật user", oldUser, newUser);

        Assert.NotNull(captured);
        Assert.NotNull(captured!.MoTa);
        Assert.DoesNotContain("SUPER_SECRET_HASH", captured.MoTa, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SECRET_REFRESH_TOKEN", captured.MoTa, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("matKhau", captured.MoTa, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phienLamMois", captured.MoTa, StringComparison.OrdinalIgnoreCase);

        var (isVersioned, summary, oldEl, newEl) = DataVersionSnapshotHelper.ParseVersionPayload(captured.MoTa);
        Assert.True(isVersioned);
        Assert.Equal("Cập nhật user", summary);
        Assert.Equal("Nguyen Van A", oldEl!.Value.GetProperty("hoTen").GetString());
        Assert.Equal("Nguyen Van A Updated", newEl!.Value.GetProperty("hoTen").GetString());
        Assert.False(newEl.Value.GetProperty("trangThai").GetBoolean());
    }

    [Fact]
    public void BuildSafeSnapshot_WithSensitiveFieldsInArbitraryObject_ShouldStripAllSecrets()
    {
        var payload = new
        {
            HoTen = "Test",
            MatKhau = "123",
            PasswordHash = "hash",
            AccessToken = "jwt.abc.def",
            RefreshToken = "refresh-xyz",
            TokenThayThe = "replaced",
            SecretKey = "my-secret",
            TrangThai = true
        };

        var snapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(payload);

        Assert.NotNull(snapshot);
        Assert.True(snapshot!.ContainsKey("hoTen"));
        Assert.True(snapshot.ContainsKey("trangThai"));
        Assert.False(snapshot.ContainsKey("matKhau"));
        Assert.False(snapshot.ContainsKey("passwordHash"));
        Assert.False(snapshot.ContainsKey("accessToken"));
        Assert.False(snapshot.ContainsKey("refreshToken"));
        Assert.False(snapshot.ContainsKey("tokenThayThe"));
        Assert.False(snapshot.ContainsKey("secretKey"));
    }

    [Fact]
    public void ParseVersionPayload_WithLegacyPlainTextOrLongJson_ShouldHandleSafely()
    {
        // 1. Legacy plain text Audit Log
        var legacy = DataVersionSnapshotHelper.ParseVersionPayload("Admin khóa tài khoản user@test.vn.");
        Assert.False(legacy.IsVersioned);
        Assert.Equal("Admin khóa tài khoản user@test.vn.", legacy.Summary);
        Assert.Null(legacy.OldValue);
        Assert.Null(legacy.NewValue);

        // 2. Large JSON (> 1000 chars) should NOT be truncated
        var longDesc = new string('A', 1500);
        var json = DataVersionSnapshotHelper.SerializeVersionPayload("Update long", new NhaHang { NhaHangId = 1, TenNhaHang = "Quan 1", MoTa = longDesc }, new NhaHang { NhaHangId = 1, TenNhaHang = "Quan 2", MoTa = longDesc });
        Assert.True(json.Length > 3000);
        var parsed = DataVersionSnapshotHelper.ParseVersionPayload(json);
        Assert.True(parsed.IsVersioned);
        Assert.Equal(longDesc, parsed.OldValue!.Value.GetProperty("moTa").GetString());
    }

    [Fact]
    public async Task AdminReportService_GetRecordTimelineAsync_ShouldAssignDescendingVersionNumbersAndHandleLegacy()
    {
        var repoMock = new Mock<IAdminReportRepository>();
        var exportMock = new Mock<IReportExportService>();
        var cacheMock = new Mock<ICacheService>();

        var v2Json = DataVersionSnapshotHelper.SerializeVersionPayload("Cập nhật giá", new { DonGia = 40000m }, new { DonGia = 50000m });
        var rows = new List<NhatKyHeThong>
        {
            new() { NhatKyHeThongId = 20, NguoiDungId = 1, HanhDong = "CAP_NHAT_MON_AN", BangDuLieu = "MonAn", KhoaBanGhi = "5", MoTa = v2Json, ThoiGian = DateTime.UtcNow },
            new() { NhatKyHeThongId = 10, NguoiDungId = 1, HanhDong = "TAO_MON_AN", BangDuLieu = "MonAn", KhoaBanGhi = "5", MoTa = "Legacy plain text", ThoiGian = DateTime.UtcNow.AddMinutes(-5) }
        };

        repoMock.Setup(r => r.GetRecordTimelinePagedAsync("MonAn", "5", 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((rows, 2));

        var service = new AdminReportService(repoMock.Object, exportMock.Object, cacheMock.Object);
        var result = await service.GetRecordTimelineAsync("MonAn", "5", 1, 10);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalCount);
        Assert.Equal(2, result.Data.Items[0].VersionNumber);
        Assert.True(result.Data.Items[0].IsVersioned);
        Assert.Equal(40000m, result.Data.Items[0].OldValue!.Value.GetProperty("donGia").GetDecimal());
        Assert.Equal(50000m, result.Data.Items[0].NewValue!.Value.GetProperty("donGia").GetDecimal());

        Assert.Equal(1, result.Data.Items[1].VersionNumber);
        Assert.False(result.Data.Items[1].IsVersioned);
        Assert.Equal("Legacy plain text", result.Data.Items[1].MoTaTomTat);
        Assert.Null(result.Data.Items[1].OldValue);
    }

    [Fact]
    public async Task AdminReportService_GetDataVersionsAsync_WhenFromDateGreaterThanToDate_ShouldReturn400()
    {
        var service = new AdminReportService(
            new Mock<IAdminReportRepository>().Object,
            new Mock<IReportExportService>().Object,
            new Mock<ICacheService>().Object);

        var result = await service.GetDataVersionsAsync(new DataVersionQueryParameters
        {
            FromDate = new DateTime(2026, 12, 20),
            ToDate = new DateTime(2026, 12, 10)
        });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }
}
