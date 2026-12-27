using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using BTL_QLGiaoHangDoAn.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace BTL_QLGiaoHangDoAn.IntegrationTests;

public class DataVersioningIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DataVersioningIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAsync(string email)
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            matKhau = CustomWebApplicationFactory.DefaultPassword
        });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        using var req = new HttpRequestMessage(method, url);
        if (!string.IsNullOrEmpty(token))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }
        return await _client.SendAsync(req);
    }

    [Fact]
    public async Task DataVersionsEndpoints_ShouldEnforceAdminOnlyAuthorization()
    {
        // 401 khi chưa đăng nhập
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions/NguoiDung/1", null)).StatusCode);

        // 403 khi Customer gọi
        var custToken = await LoginAsync("cust1@test.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions", custToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions/NguoiDung/1", custToken)).StatusCode);

        // 200 khi Admin gọi
        var adminToken = await LoginAsync("admin@test.local");
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions", adminToken)).StatusCode);
    }

    [Fact]
    public async Task UserLifecycle_CreateUpdateSoftDeleteRestore_ShouldRecordVersionedHistoryWithoutSensitiveData()
    {
        var adminToken = await LoginAsync("admin@test.local");
        var email = $"versioned_{Guid.NewGuid():N}@test.local";

        // 1. Tạo tài khoản (v1)
        var createResp = await SendAsAsync(HttpMethod.Post, "/api/v1/users", adminToken, new
        {
            hoTen = "User Version 1",
            email,
            matKhau = "VerySecret@999",
            vaiTro = AppRoles.Customer,
            trangThai = true
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var userId = createDoc.RootElement.GetProperty("data").GetProperty("nguoiDungId").GetInt32();

        // 2. Cập nhật tài khoản (v2)
        var updateResp = await SendAsAsync(HttpMethod.Put, $"/api/v1/users/{userId}", adminToken, new
        {
            hoTen = "User Version 2",
            soDienThoai = "0909888777",
            diaChi = "Ha Noi",
            vaiTro = AppRoles.Customer
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // 3. Xóa mềm tài khoản (v3)
        var deleteResp = await SendAsAsync(HttpMethod.Delete, $"/api/v1/users/{userId}", adminToken);
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);

        // 4. Khôi phục tài khoản (v4)
        var restoreResp = await SendAsAsync(HttpMethod.Patch, $"/api/v1/users/{userId}/restore", adminToken);
        Assert.Equal(HttpStatusCode.OK, restoreResp.StatusCode);

        // 5. Tra cứu timeline /api/v1/admin/data-versions/NguoiDung/{userId}
        var timelineResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/admin/data-versions/NguoiDung/{userId}?page=1&pageSize=10", adminToken);
        Assert.Equal(HttpStatusCode.OK, timelineResp.StatusCode);
        var rawJson = await timelineResp.Content.ReadAsStringAsync();

        // Tuyệt đối không lọt mật khẩu
        Assert.DoesNotContain("VerySecret@999", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("matKhau", rawJson, StringComparison.OrdinalIgnoreCase);

        using var timelineDoc = JsonDocument.Parse(rawJson);
        var data = timelineDoc.RootElement.GetProperty("data");
        Assert.Equal(4, data.GetProperty("totalCount").GetInt32());

        var items = data.GetProperty("items");
        // Mới nhất trước: v4 (KHOI_PHUC) -> v3 (XOA_MEM) -> v2 (CAP_NHAT) -> v1 (TAO)
        Assert.Equal(4, items[0].GetProperty("versionNumber").GetInt32());
        Assert.Equal("KHOI_PHUC_TAI_KHOAN", items[0].GetProperty("hanhDong").GetString());
        Assert.True(items[0].GetProperty("oldValue").GetProperty("isDeleted").GetBoolean());
        Assert.False(items[0].GetProperty("newValue").GetProperty("isDeleted").GetBoolean());

        Assert.Equal(3, items[1].GetProperty("versionNumber").GetInt32());
        Assert.Equal("XOA_MEM_TAI_KHOAN", items[1].GetProperty("hanhDong").GetString());
        Assert.False(items[1].GetProperty("oldValue").GetProperty("isDeleted").GetBoolean());
        Assert.True(items[1].GetProperty("newValue").GetProperty("isDeleted").GetBoolean());

        Assert.Equal(2, items[2].GetProperty("versionNumber").GetInt32());
        Assert.Equal("CAP_NHAT_TAI_KHOAN", items[2].GetProperty("hanhDong").GetString());
        Assert.Equal("User Version 1", items[2].GetProperty("oldValue").GetProperty("hoTen").GetString());
        Assert.Equal("User Version 2", items[2].GetProperty("newValue").GetProperty("hoTen").GetString());

        Assert.Equal(1, items[3].GetProperty("versionNumber").GetInt32());
        Assert.Equal("TAO_TAI_KHOAN", items[3].GetProperty("hanhDong").GetString());
        Assert.Equal(JsonValueKind.Null, items[3].GetProperty("oldValue").ValueKind);
        Assert.Equal("User Version 1", items[3].GetProperty("newValue").GetProperty("hoTen").GetString());

        // 6. Kiểm tra lọc + phân trang trên /api/v1/admin/data-versions
        var pagedResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/admin/data-versions?bangDuLieu=NguoiDung&khoaBanGhi={userId}&page=1&pageSize=2", adminToken);
        Assert.Equal(HttpStatusCode.OK, pagedResp.StatusCode);
        using var pagedDoc = JsonDocument.Parse(await pagedResp.Content.ReadAsStringAsync());
        Assert.Equal(4, pagedDoc.RootElement.GetProperty("data").GetProperty("totalCount").GetInt32());
        Assert.Equal(2, pagedDoc.RootElement.GetProperty("data").GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task LegacyPlainTextAuditLog_ShouldBeReturnedSafelyWithoutErrors()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                NguoiDungId = _factory.AdminUserId,
                HanhDong = "LEGACY_ACTION",
                BangDuLieu = "NhaHang",
                KhoaBanGhi = "9999",
                MoTa = "Bản ghi Audit Log cũ dạng văn bản thuần",
                ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var adminToken = await LoginAsync("admin@test.local");
        var resp = await SendAsAsync(HttpMethod.Get, "/api/v1/admin/data-versions/NhaHang/9999", adminToken);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var item = doc.RootElement.GetProperty("data").GetProperty("items")[0];
        Assert.False(item.GetProperty("isVersioned").GetBoolean());
        Assert.Equal("Bản ghi Audit Log cũ dạng văn bản thuần", item.GetProperty("moTaTomTat").GetString());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("oldValue").ValueKind);
        Assert.Equal(JsonValueKind.Null, item.GetProperty("newValue").ValueKind);
    }
}
