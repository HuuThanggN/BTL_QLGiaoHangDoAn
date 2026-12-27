using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;

namespace BTL_QLGiaoHangDoAn.IntegrationTests;

public class SoftDeleteRestoreIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public SoftDeleteRestoreIntegrationTests(CustomWebApplicationFactory factory)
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
    public async Task ShipperAndRestoreEndpoints_ShouldEnforceAdminOnly401And403()
    {
        // 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Get, "/api/v1/shippers", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Delete, $"/api/v1/shippers/{_factory.Shipper2Id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/shippers/{_factory.Shipper2Id}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Patch, "/api/v1/categories/1/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/foods/{_factory.Food1Id}/restore", null)).StatusCode);

        // 403 for Customer
        var custToken = await LoginAsync("cust1@test.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Get, "/api/v1/shippers", custToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Delete, $"/api/v1/shippers/{_factory.Shipper2Id}", custToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/shippers/{_factory.Shipper2Id}/restore", custToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Patch, "/api/v1/categories/1/restore", custToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/foods/{_factory.Food1Id}/restore", custToken)).StatusCode);
    }

    [Fact]
    public async Task Shipper_SoftDeleteAndRestore_ShouldHideViaGlobalFilterKeepInactiveAndRecordVersions()
    {
        var adminToken = await LoginAsync("admin@test.local");

        // 1. Xóa mềm Shipper2 (không có lượt giao hàng hoạt động) -> 200
        var delResp = await SendAsAsync(HttpMethod.Delete, $"/api/v1/shippers/{_factory.Shipper2Id}", adminToken);
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 2. Global Query Filter phải ẩn Shipper2 khỏi GET /api/v1/shippers
        var listResp = await SendAsAsync(HttpMethod.Get, "/api/v1/shippers?page=1&pageSize=50", adminToken);
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadAsStringAsync();
        using var listDoc = JsonDocument.Parse(listJson);
        var ids = listDoc.RootElement.GetProperty("data").GetProperty("items")
            .EnumerateArray().Select(x => x.GetProperty("nguoiGiaoHangId").GetInt32()).ToList();
        Assert.DoesNotContain(_factory.Shipper2Id, ids);

        // 3. Khôi phục Shipper2 -> 200, giữ TrangThaiHoatDong = false
        var restoreResp = await SendAsAsync(HttpMethod.Patch, $"/api/v1/shippers/{_factory.Shipper2Id}/restore", adminToken);
        Assert.Equal(HttpStatusCode.OK, restoreResp.StatusCode);
        using var restoreDoc = JsonDocument.Parse(await restoreResp.Content.ReadAsStringAsync());
        Assert.False(restoreDoc.RootElement.GetProperty("data").GetProperty("trangThaiHoatDong").GetBoolean());

        // 4. Kiểm tra Data Versioning ghi nhận đủ XOA_MEM_SHIPPER & KHOI_PHUC_SHIPPER với AdminUserId
        var timelineResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/admin/data-versions/NguoiGiaoHang/{_factory.Shipper2Id}", adminToken);
        Assert.Equal(HttpStatusCode.OK, timelineResp.StatusCode);
        using var timelineDoc = JsonDocument.Parse(await timelineResp.Content.ReadAsStringAsync());
        var items = timelineDoc.RootElement.GetProperty("data").GetProperty("items");
        Assert.True(items.GetArrayLength() >= 2);
        Assert.Equal("KHOI_PHUC_SHIPPER", items[0].GetProperty("hanhDong").GetString());
        Assert.Equal(_factory.AdminUserId, items[0].GetProperty("nguoiDungId").GetInt32());
        Assert.True(items[0].GetProperty("oldValue").GetProperty("isDeleted").GetBoolean());
        Assert.False(items[0].GetProperty("newValue").GetProperty("isDeleted").GetBoolean());
    }

    [Fact]
    public async Task ActiveOrderAndActiveDelivery_ShouldBlockRestaurantAndShipperSoftDelete()
    {
        var cust1Token = await LoginAsync("cust1@test.local");
        var rest1Token = await LoginAsync("rest1@test.local");
        var adminToken = await LoginAsync("admin@test.local");

        // Tạo đơn hàng Pending tại Restaurant1 -> Xác nhận -> Gán Shipper1 (Assigned)
        var createResp = await SendAsAsync(HttpMethod.Post, "/api/v1/orders", cust1Token, new
        {
            nhaHangId = _factory.Restaurant1Id,
            diaChiGiaoHang = "99 Nguyen Trai",
            tenNguoiNhan = "Le Van D",
            soDienThoaiNhan = "0901112223",
            phuongThucThanhToan = PaymentMethods.COD,
            items = new[] { new { monAnId = _factory.Food1Id, soLuong = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        using var orderDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var orderId = orderDoc.RootElement.GetProperty("data").GetProperty("donHangId").GetInt32();

        // Không cho xóa mềm Restaurant1 khi đang có đơn hàng hoạt động -> 400
        var delRestResp = await SendAsAsync(HttpMethod.Delete, $"/api/v1/restaurants/{_factory.Restaurant1Id}", adminToken);
        Assert.Equal(HttpStatusCode.BadRequest, delRestResp.StatusCode);

        // Xác nhận đơn & gán Shipper1 -> Không cho xóa mềm Shipper1 -> 400
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/orders/{orderId}/confirm", rest1Token)).StatusCode);
        var listDelResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/deliveries?donHangId={orderId}", adminToken);
        using var delListDoc = JsonDocument.Parse(await listDelResp.Content.ReadAsStringAsync());
        var deliveryId = delListDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("giaoHangId").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Post, $"/api/v1/deliveries/{deliveryId}/assign", adminToken, new { nguoiGiaoHangId = _factory.Shipper1Id })).StatusCode);

        var delShipperResp = await SendAsAsync(HttpMethod.Delete, $"/api/v1/shippers/{_factory.Shipper1Id}", adminToken);
        Assert.Equal(HttpStatusCode.BadRequest, delShipperResp.StatusCode);
    }

    [Fact]
    public async Task CategoryAndFood_SoftDeleteAndRestore_ShouldCheckParentIntegrityAndGlobalFilter()
    {
        var adminToken = await LoginAsync("admin@test.local");

        // Tạo Category mới & Food mới tại Restaurant2
        var catResp = await SendAsAsync(HttpMethod.Post, "/api/v1/categories", adminToken, new
        {
            nhaHangId = _factory.Restaurant2Id,
            tenDanhMuc = $"DanhMucTest_{Guid.NewGuid():N}",
            trangThai = true
        });
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        using var catDoc = JsonDocument.Parse(await catResp.Content.ReadAsStringAsync());
        var catId = catDoc.RootElement.GetProperty("data").GetProperty("danhMucMonAnId").GetInt32();

        // Lấy MenuId của Restaurant2
        var menusResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/menus?nhaHangId={_factory.Restaurant2Id}", adminToken);
        using var menusDoc = JsonDocument.Parse(await menusResp.Content.ReadAsStringAsync());
        var menuId = menusDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("thucDonId").GetInt32();

        var foodResp = await SendAsAsync(HttpMethod.Post, "/api/v1/foods", adminToken, new
        {
            thucDonId = menuId,
            danhMucMonAnId = catId,
            tenMonAn = "Mon Test Restore",
            donGia = 35000m,
            trangThai = false
        });
        Assert.Equal(HttpStatusCode.Created, foodResp.StatusCode);
        using var foodDoc = JsonDocument.Parse(await foodResp.Content.ReadAsStringAsync());
        var foodId = foodDoc.RootElement.GetProperty("data").GetProperty("monAnId").GetInt32();

        // Xóa mềm Food -> Global Filter trả 404 khi GET -> Xóa mềm Category
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Delete, $"/api/v1/foods/{foodId}", adminToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsAsync(HttpMethod.Get, $"/api/v1/foods/{foodId}", adminToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Delete, $"/api/v1/categories/{catId}", adminToken)).StatusCode);

        // Thử Restore Food khi Category cha đang bị xóa mềm -> phải bị từ chối 400
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/foods/{foodId}/restore", adminToken)).StatusCode);

        // Restore Category trước -> 200 -> rồi Restore Food -> 200 (giữ nguyên trangThai = false)
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/categories/{catId}/restore", adminToken)).StatusCode);
        var restoreFoodResp = await SendAsAsync(HttpMethod.Patch, $"/api/v1/foods/{foodId}/restore", adminToken);
        Assert.Equal(HttpStatusCode.OK, restoreFoodResp.StatusCode);
        using var restoredFoodDoc = JsonDocument.Parse(await restoreFoodResp.Content.ReadAsStringAsync());
        Assert.False(restoredFoodDoc.RootElement.GetProperty("data").GetProperty("trangThai").GetBoolean());
    }
}
