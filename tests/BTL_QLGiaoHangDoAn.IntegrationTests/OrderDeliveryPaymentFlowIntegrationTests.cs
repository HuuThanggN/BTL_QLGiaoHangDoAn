using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;

namespace BTL_QLGiaoHangDoAn.IntegrationTests;

public class OrderDeliveryPaymentFlowIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public OrderDeliveryPaymentFlowIntegrationTests(CustomWebApplicationFactory factory)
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

    private async Task<HttpResponseMessage> SendAsAsync(HttpMethod method, string url, string token, object? body = null)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }
        return await _client.SendAsync(req);
    }

    [Fact]
    public async Task FullCodOrderDeliveryPaymentAndNotificationFlow_ShouldSucceed()
    {
        var cust1Token = await LoginAsync("cust1@test.local");
        var cust2Token = await LoginAsync("cust2@test.local");
        var rest1Token = await LoginAsync("rest1@test.local");
        var rest2Token = await LoginAsync("rest2@test.local");
        var adminToken = await LoginAsync("admin@test.local");
        var ship1Token = await LoginAsync("shipper1@test.local");
        var ship2Token = await LoginAsync("shipper2@test.local");

        // 1. Customer1 đặt đơn COD gồm 2 Cơm tấm (45k) + 1 Trà đá (10k) = 100k + 15k ship = 115k
        var createOrderResp = await SendAsAsync(HttpMethod.Post, "/api/v1/orders", cust1Token, new
        {
            nhaHangId = _factory.Restaurant1Id,
            diaChiGiaoHang = "10 Nguyen Hue, Q1",
            tenNguoiNhan = "Nguyen Van A",
            soDienThoaiNhan = "0901234567",
            phuongThucThanhToan = PaymentMethods.COD,
            items = new[]
            {
                new { monAnId = _factory.Food1Id, soLuong = 2 },
                new { monAnId = _factory.Food2Id, soLuong = 1 }
            }
        });
        Assert.Equal(HttpStatusCode.Created, createOrderResp.StatusCode);

        using var orderDoc = JsonDocument.Parse(await createOrderResp.Content.ReadAsStringAsync());
        var orderData = orderDoc.RootElement.GetProperty("data");
        var orderId = orderData.GetProperty("donHangId").GetInt32();
        Assert.Equal(100000m, orderData.GetProperty("tongTienMonAn").GetDecimal());
        Assert.Equal(15000m, orderData.GetProperty("phiGiaoHang").GetDecimal());
        Assert.Equal(115000m, orderData.GetProperty("tongTien").GetDecimal());
        Assert.Equal(OrderStatuses.Pending, orderData.GetProperty("trangThaiDonHang").GetString());

        // 2. Customer2 không được xem đơn của Customer1 -> 403
        var otherCustView = await SendAsAsync(HttpMethod.Get, $"/api/v1/orders/{orderId}", cust2Token);
        Assert.Equal(HttpStatusCode.Forbidden, otherCustView.StatusCode);

        // 3. Restaurant2 không được xác nhận đơn của Restaurant1 -> 403
        var otherRestConfirm = await SendAsAsync(HttpMethod.Patch, $"/api/v1/orders/{orderId}/confirm", rest2Token);
        Assert.Equal(HttpStatusCode.Forbidden, otherRestConfirm.StatusCode);

        // 4. Restaurant1 xác nhận đơn -> tạo tự động Delivery (Pending)
        var confirmResp = await SendAsAsync(HttpMethod.Patch, $"/api/v1/orders/{orderId}/confirm", rest1Token);
        Assert.Equal(HttpStatusCode.OK, confirmResp.StatusCode);

        // 5. Admin tìm lượt giao hàng của đơn vừa xác nhận & phân công Shipper1
        var listDeliveriesResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/deliveries?donHangId={orderId}", adminToken);
        Assert.Equal(HttpStatusCode.OK, listDeliveriesResp.StatusCode);
        using var delListDoc = JsonDocument.Parse(await listDeliveriesResp.Content.ReadAsStringAsync());
        var deliveryId = delListDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("giaoHangId").GetInt32();

        var assignResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/deliveries/{deliveryId}/assign", adminToken, new
        {
            nguoiGiaoHangId = _factory.Shipper1Id
        });
        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);

        // 6. Shipper2 không được nhận đơn của Shipper1 -> 403
        var ship2Accept = await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{deliveryId}/accept", ship2Token);
        Assert.Equal(HttpStatusCode.Forbidden, ship2Accept.StatusCode);

        // 7. Shipper1 chấp nhận -> cập nhật GPS -> lấy hàng -> bắt đầu giao -> hoàn thành giao
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{deliveryId}/accept", ship1Token)).StatusCode);

        var gpsResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/deliveries/{deliveryId}/locations", ship1Token, new
        {
            viDo = 10.7769m,
            kinhDo = 106.7009m,
            doChinhXac = 8.5
        });
        Assert.Equal(HttpStatusCode.Created, gpsResp.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{deliveryId}/pickup", ship1Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{deliveryId}/start", ship1Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{deliveryId}/complete", ship1Token)).StatusCode);

        // 8. Kiểm tra đơn hàng đã đồng bộ sang Completed
        var completedOrderResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/orders/{orderId}", cust1Token);
        using var completedOrderDoc = JsonDocument.Parse(await completedOrderResp.Content.ReadAsStringAsync());
        Assert.Equal(OrderStatuses.Completed, completedOrderDoc.RootElement.GetProperty("data").GetProperty("trangThaiDonHang").GetString());

        // 9. Lấy hóa đơn tự động tạo & Shipper1 xác nhận thu tiền COD -> Paid
        var invListResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/invoices/my-invoices?donHangId={orderId}", cust1Token);
        Assert.Equal(HttpStatusCode.OK, invListResp.StatusCode);
        using var invListDoc = JsonDocument.Parse(await invListResp.Content.ReadAsStringAsync());
        var invoiceId = invListDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("hoaDonId").GetInt32();

        var confirmCodResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/confirm-cod", ship1Token);
        Assert.Equal(HttpStatusCode.OK, confirmCodResp.StatusCode);
        using var codDoc = JsonDocument.Parse(await confirmCodResp.Content.ReadAsStringAsync());
        Assert.Equal(PaymentStatuses.Paid, codDoc.RootElement.GetProperty("data").GetProperty("trangThaiThanhToan").GetString());

        // 10. Kiểm tra Notification API của Customer1 (BackgroundWorker xử lý bất đồng bộ nên đợi nhẹ)
        await Task.Delay(300);
        var notifResp = await SendAsAsync(HttpMethod.Get, "/api/v1/notifications/my-notifications", cust1Token);
        Assert.Equal(HttpStatusCode.OK, notifResp.StatusCode);

        // 11. Kiểm tra Admin Revenue Report ghi nhận doanh thu COD >= 115,000
        var revResp = await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/revenue", adminToken);
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);
        using var revDoc = JsonDocument.Parse(await revResp.Content.ReadAsStringAsync());
        Assert.True(revDoc.RootElement.GetProperty("data").GetProperty("doanhThuCOD").GetDecimal() >= 115000m);
    }

    [Fact]
    public async Task OnlinePaymentAndRefundFlow_ShouldRejectForgedPayloadAndCompleteRefund()
    {
        var cust1Token = await LoginAsync("cust1@test.local");
        var rest1Token = await LoginAsync("rest1@test.local");
        var adminToken = await LoginAsync("admin@test.local");

        // 1. Tạo đơn Online
        var createResp = await SendAsAsync(HttpMethod.Post, "/api/v1/orders", cust1Token, new
        {
            nhaHangId = _factory.Restaurant1Id,
            diaChiGiaoHang = "20 Le Loi",
            tenNguoiNhan = "Nguyen B",
            soDienThoaiNhan = "0909999888",
            phuongThucThanhToan = PaymentMethods.Online,
            items = new[] { new { monAnId = _factory.Food1Id, soLuong = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        using var orderDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var orderId = orderDoc.RootElement.GetProperty("data").GetProperty("donHangId").GetInt32();

        var invListResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/invoices/my-invoices?donHangId={orderId}", cust1Token);
        using var invListDoc = JsonDocument.Parse(await invListResp.Content.ReadAsStringAsync());
        var invoiceId = invListDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("hoaDonId").GetInt32();

        // 2. Client giả mạo trạng thái Paid -> 400
        var forgedResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/pay", cust1Token, new
        {
            trangThaiThanhToan = "Paid"
        });
        Assert.Equal(HttpStatusCode.BadRequest, forgedResp.StatusCode);

        // 3. Khởi tạo thanh toán hợp lệ -> lấy MaGiaoDich
        var payResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/pay", cust1Token, new { });
        Assert.Equal(HttpStatusCode.OK, payResp.StatusCode);
        using var payDoc = JsonDocument.Parse(await payResp.Content.ReadAsStringAsync());
        var txnCode = payDoc.RootElement.GetProperty("data").GetProperty("maGiaoDich").GetString()!;

        // 4. Mô phỏng thanh toán thành công (Development) -> Paid
        var simPayResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/simulate-payment-result", cust1Token, new
        {
            maGiaoDich = txnCode,
            isSuccess = true
        });
        Assert.Equal(HttpStatusCode.OK, simPayResp.StatusCode);

        // 5. Nhà hàng từ chối đơn đã thanh toán Online -> Cancelled -> Admin yêu cầu & hoàn tất hoàn tiền
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/orders/{orderId}/reject", rest1Token, new { lyDo = "Het mon" })).StatusCode);

        var refundReqResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/refund", adminToken, new { lyDo = "Nha hang tu choi" });
        Assert.Equal(HttpStatusCode.OK, refundReqResp.StatusCode);

        var simRefundResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/invoices/{invoiceId}/simulate-refund-result", adminToken, new { isSuccess = true });
        Assert.Equal(HttpStatusCode.OK, simRefundResp.StatusCode);
        using var refundDoc = JsonDocument.Parse(await simRefundResp.Content.ReadAsStringAsync());
        Assert.Equal(PaymentStatuses.Refunded, refundDoc.RootElement.GetProperty("data").GetProperty("trangThaiThanhToan").GetString());
    }

    [Fact]
    public async Task DeliveryRejectAndReassign_ShouldCreateNewDeliveryRecordAndPreserveHistory()
    {
        var cust1Token = await LoginAsync("cust1@test.local");
        var rest1Token = await LoginAsync("rest1@test.local");
        var adminToken = await LoginAsync("admin@test.local");
        var ship1Token = await LoginAsync("shipper1@test.local");

        var createResp = await SendAsAsync(HttpMethod.Post, "/api/v1/orders", cust1Token, new
        {
            nhaHangId = _factory.Restaurant1Id,
            diaChiGiaoHang = "30 Tran Hung Dao",
            tenNguoiNhan = "Tran C",
            soDienThoaiNhan = "0905555666",
            phuongThucThanhToan = PaymentMethods.COD,
            items = new[] { new { monAnId = _factory.Food1Id, soLuong = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        using var orderDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var orderId = orderDoc.RootElement.GetProperty("data").GetProperty("donHangId").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/orders/{orderId}/confirm", rest1Token)).StatusCode);

        var listDelResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/deliveries?donHangId={orderId}", adminToken);
        using var listDoc = JsonDocument.Parse(await listDelResp.Content.ReadAsStringAsync());
        var firstDeliveryId = listDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("giaoHangId").GetInt32();

        // Gán Shipper1 -> Shipper1 từ chối
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Post, $"/api/v1/deliveries/{firstDeliveryId}/assign", adminToken, new { nguoiGiaoHangId = _factory.Shipper1Id })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Patch, $"/api/v1/deliveries/{firstDeliveryId}/reject", ship1Token, new { lyDoTuChoi = "Xe het xang" })).StatusCode);

        // Admin phân công lại cho Shipper2 -> tạo bản ghi GiaoHang mới (201)
        var reassignResp = await SendAsAsync(HttpMethod.Post, $"/api/v1/deliveries/{firstDeliveryId}/assign", adminToken, new { nguoiGiaoHangId = _factory.Shipper2Id });
        Assert.Equal(HttpStatusCode.Created, reassignResp.StatusCode);
        using var reassignDoc = JsonDocument.Parse(await reassignResp.Content.ReadAsStringAsync());
        var secondDeliveryId = reassignDoc.RootElement.GetProperty("data").GetProperty("giaoHangId").GetInt32();
        Assert.NotEqual(firstDeliveryId, secondDeliveryId);

        // Bản ghi cũ vẫn giữ nguyên Rejected + lý do từ chối
        var oldDelResp = await SendAsAsync(HttpMethod.Get, $"/api/v1/deliveries/{firstDeliveryId}", adminToken);
        using var oldDelDoc = JsonDocument.Parse(await oldDelResp.Content.ReadAsStringAsync());
        Assert.Equal(DeliveryStatuses.Rejected, oldDelDoc.RootElement.GetProperty("data").GetProperty("trangThaiGiaoHang").GetString());
        Assert.Equal("Xe het xang", oldDelDoc.RootElement.GetProperty("data").GetProperty("lyDoTuChoi").GetString());
    }

    [Fact]
    public async Task RestaurantMenuAndAdminExportEndpoints_ShouldWorkEndToEnd()
    {
        var cust1Token = await LoginAsync("cust1@test.local");
        var adminToken = await LoginAsync("admin@test.local");

        // Customer xem danh sách nhà hàng & món ăn đang hoạt động
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/restaurants", cust1Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/foods", cust1Token)).StatusCode);

        // Admin xem báo cáo đơn hàng, nhà hàng, audit logs và xuất CSV/Excel/PDF
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/orders", adminToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/restaurants", adminToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/completed-orders", adminToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsAsync(HttpMethod.Get, "/api/v1/admin/audit-logs", adminToken)).StatusCode);

        var csvResp = await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/export/csv?type=revenue", adminToken);
        Assert.Equal(HttpStatusCode.OK, csvResp.StatusCode);
        Assert.True((await csvResp.Content.ReadAsByteArrayAsync()).Length > 10);

        var excelResp = await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/export/excel?type=orders", adminToken);
        Assert.Equal(HttpStatusCode.OK, excelResp.StatusCode);
        Assert.True((await excelResp.Content.ReadAsByteArrayAsync()).Length > 100);

        var pdfResp = await SendAsAsync(HttpMethod.Get, "/api/v1/admin/reports/export/pdf?type=revenue", adminToken);
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        Assert.True((await pdfResp.Content.ReadAsByteArrayAsync()).Length > 100);
    }
}
