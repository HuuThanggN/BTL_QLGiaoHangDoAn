using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;

namespace BTL_QLGiaoHangDoAn.IntegrationTests;

public class AuthAndRbacIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthAndRbacIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAndGetAccessTokenAsync(string email, string password = CustomWebApplicationFactory.DefaultPassword)
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/auth/login", new { email, matKhau = password });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task Register_ShouldForceCustomerRoleAndRejectDuplicateEmail()
    {
        var email = $"newcust_{Guid.NewGuid():N}@test.local";
        var registerResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            hoTen = "Khach Hang Moi",
            email,
            matKhau = "StrongPass@123",
            soDienThoai = "0909123456",
            diaChi = "TP.HCM",
            vaiTro = "Admin" // Cố tình gửi Admin -> Backend phải bỏ qua và gán Customer
        });

        Assert.Equal(HttpStatusCode.Created, registerResp.StatusCode);
        using var doc = JsonDocument.Parse(await registerResp.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(AppRoles.Customer, data.GetProperty("vaiTro").GetString());
        Assert.False(data.TryGetProperty("matKhau", out _));

        // Đăng ký trùng email -> 409
        var dupResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            hoTen = "Khach Trung",
            email,
            matKhau = "StrongPass@123"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrLockedAccount_ShouldReturn401Or403()
    {
        var wrongPassResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "cust1@test.local",
            matKhau = "WrongPass@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassResp.StatusCode);

        var lockedResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "locked@test.local",
            matKhau = CustomWebApplicationFactory.DefaultPassword
        });
        Assert.Equal(HttpStatusCode.Forbidden, lockedResp.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ShouldReturn401_AndWithToken_ShouldReturn200()
    {
        var unauthResp = await _client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResp.StatusCode);

        var token = await LoginAndGetAccessTokenAsync("cust1@test.local");
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var authResp = await _client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, authResp.StatusCode);
    }

    [Fact]
    public async Task Rbac_CustomerCallingAdminEndpoints_ShouldReturn403_AdminShouldReturn200()
    {
        var customerToken = await LoginAndGetAccessTokenAsync("cust1@test.local");
        using var custReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/dashboard");
        custReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var custResp = await _client.SendAsync(custReq);
        Assert.Equal(HttpStatusCode.Forbidden, custResp.StatusCode);

        var adminToken = await LoginAndGetAccessTokenAsync("admin@test.local");
        using var adminReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/dashboard");
        adminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminResp = await _client.SendAsync(adminReq);
        Assert.Equal(HttpStatusCode.OK, adminResp.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_RotationAndLogout_ShouldWorkCorrectly()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@test.local",
            matKhau = CustomWebApplicationFactory.DefaultPassword
        });
        loginResp.EnsureSuccessStatusCode();
        using var loginDoc = JsonDocument.Parse(await loginResp.Content.ReadAsStringAsync());
        var refreshToken1 = loginDoc.RootElement.GetProperty("data").GetProperty("refreshToken").GetString()!;

        // Refresh lần 1 -> 200 & cấp token mới
        var refreshResp = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new { refreshToken = refreshToken1 });
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        using var refreshDoc = JsonDocument.Parse(await refreshResp.Content.ReadAsStringAsync());
        var refreshToken2 = refreshDoc.RootElement.GetProperty("data").GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(refreshToken1, refreshToken2);

        // Dùng lại token cũ đã xoay vòng -> 401
        var reuseResp = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new { refreshToken = refreshToken1 });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);

        // Logout thu hồi token mới -> 200
        var logoutResp = await _client.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = refreshToken2 });
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnHealthy()
    {
        var resp = await _client.GetAsync("/api/health/database");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}
