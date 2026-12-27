using System.Security.Cryptography;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Payments;

public class SimulatedPaymentGatewayService : IPaymentGatewayService
{
    public string GenerateTransactionCode(int hoaDonId)
    {
        var randomHex = Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
        return $"PAY-{hoaDonId:D6}-{DateTime.UtcNow:yyyyMMddHHmmss}-{randomHex}";
    }

    public string GeneratePaymentUrl(int hoaDonId, decimal amount, string transactionCode)
        => $"/api/invoices/{hoaDonId}/simulate-payment-result?maGiaoDich={Uri.EscapeDataString(transactionCode)}&amount={amount:0.00}";
}
