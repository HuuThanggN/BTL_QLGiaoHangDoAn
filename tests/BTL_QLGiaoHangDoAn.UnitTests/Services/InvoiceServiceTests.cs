using System.Text.Json;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Payments;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Application.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Moq;

namespace BTL_QLGiaoHangDoAn.UnitTests.Services;

public class InvoiceServiceTests
{
    private readonly Mock<IInvoiceRepository> _invoiceRepoMock = new();
    private readonly Mock<IRestaurantRepository> _restaurantRepoMock = new();
    private readonly Mock<IPaymentGatewayService> _gatewayMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();

    private InvoiceService CreateService() => new(
        _invoiceRepoMock.Object,
        _restaurantRepoMock.Object,
        _gatewayMock.Object,
        _notificationMock.Object);

    private static HoaDon CreateInvoice(int id = 1, string method = PaymentMethods.Online, string status = PaymentStatuses.Unpaid) => new()
    {
        HoaDonId = id,
        DonHangId = 100,
        PhuongThucThanhToan = method,
        TrangThaiThanhToan = status,
        TongTien = 115000m,
        MaGiaoDich = "TXN-1-TEST",
        DonHang = new DonHang
        {
            DonHangId = 100,
            NguoiDungId = 50,
            NhaHangId = 10,
            TrangThaiDonHang = OrderStatuses.Completed,
            NhaHang = new NhaHang { NhaHangId = 10, NguoiDungId = 20, TenNhaHang = "Quan A" }
        }
    };

    [Fact]
    public async Task GetInvoiceByIdAsync_ByOtherCustomer_ShouldReturn403()
    {
        _invoiceRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateInvoice());

        var service = CreateService();
        var result = await service.GetInvoiceByIdAsync(1, currentUserId: 99, role: AppRoles.Customer);

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task GetInvoiceByIdAsync_ByOwnerCustomer_ShouldReturn200()
    {
        _invoiceRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateInvoice());

        var service = CreateService();
        var result = await service.GetInvoiceByIdAsync(1, currentUserId: 50, role: AppRoles.Customer);

        Assert.True(result.Success);
        Assert.Equal(115000m, result.Data!.TongTien);
    }

    [Fact]
    public async Task InitiateOnlinePaymentAsync_WithForgedClientStatusField_ShouldReturn400()
    {
        var request = new InitiatePaymentRequest
        {
            ExtraFields = new Dictionary<string, JsonElement>
            {
                ["trangThaiThanhToan"] = JsonDocument.Parse("\"Paid\"").RootElement
            }
        };

        var service = CreateService();
        var result = await service.InitiateOnlinePaymentAsync(1, request, customerUserId: 50);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task InitiateOnlinePaymentAsync_WhenValid_ShouldReturnPaymentUrl()
    {
        var invoice = CreateInvoice(1, PaymentMethods.Online, PaymentStatuses.Unpaid);
        _invoiceRepoMock.Setup(r => r.InitiateOnlinePaymentInTransactionAsync(
                1, 50, It.IsAny<Func<int, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, 200, "Khởi tạo thành công.", invoice));
        _gatewayMock.Setup(g => g.GeneratePaymentUrl(1, 115000m, "TXN-1-TEST"))
            .Returns("https://sandbox.pay/1");

        var service = CreateService();
        var result = await service.InitiateOnlinePaymentAsync(1, new InitiatePaymentRequest(), customerUserId: 50);

        Assert.True(result.Success);
        Assert.Equal("https://sandbox.pay/1", result.Data!.PaymentUrl);
    }

    [Fact]
    public async Task SimulatePaymentResultAsync_InProduction_ShouldReturn403()
    {
        var service = CreateService();
        var result = await service.SimulatePaymentResultAsync(
            1,
            new SimulatePaymentResultRequest { MaGiaoDich = "TXN-1", IsSuccess = true },
            actorUserId: 50,
            isAdmin: false,
            isDevelopment: false,
            ipAddress: "127.0.0.1");

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task SimulatePaymentResultAsync_InDevelopment_WhenPaid_ShouldNotifyCustomer()
    {
        var paidInvoice = CreateInvoice(1, PaymentMethods.Online, PaymentStatuses.Paid);
        _invoiceRepoMock.Setup(r => r.ApplySimulatedPaymentResultInTransactionAsync(
                1, 50, false, "TXN-1-TEST", true, "127.0.0.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, 200, "Thanh toán thành công.", paidInvoice));

        var service = CreateService();
        var result = await service.SimulatePaymentResultAsync(
            1,
            new SimulatePaymentResultRequest { MaGiaoDich = "TXN-1-TEST", IsSuccess = true },
            actorUserId: 50,
            isAdmin: false,
            isDevelopment: true,
            ipAddress: "127.0.0.1");

        Assert.True(result.Success);
        Assert.Equal(PaymentStatuses.Paid, result.Data!.TrangThaiThanhToan);
        _notificationMock.Verify(n => n.EnqueueNotificationAsync(
            50, It.IsAny<string>(), It.IsAny<string>(), "PAYMENT_ONLINE_SUCCEEDED", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SimulateRefundResultAsync_InProduction_ShouldReturn403()
    {
        var service = CreateService();
        var result = await service.SimulateRefundResultAsync(
            1,
            new SimulateRefundResultRequest { IsSuccess = true },
            adminUserId: 1,
            isDevelopment: false,
            ipAddress: "127.0.0.1");

        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task ConfirmCodAsync_WhenSuccess_ShouldNotifyCustomer()
    {
        var paidCod = CreateInvoice(1, PaymentMethods.COD, PaymentStatuses.Paid);
        _invoiceRepoMock.Setup(r => r.ConfirmCodInTransactionAsync(1, 30, false, "127.0.0.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, 200, "Thu tiền COD thành công.", paidCod));

        var service = CreateService();
        var result = await service.ConfirmCodAsync(1, actorUserId: 30, isAdmin: false, ipAddress: "127.0.0.1");

        Assert.True(result.Success);
        _notificationMock.Verify(n => n.EnqueueNotificationAsync(
            50, It.IsAny<string>(), It.IsAny<string>(), "PAYMENT_COD_CONFIRMED", It.IsAny<CancellationToken>()), Times.Once);
    }
}
