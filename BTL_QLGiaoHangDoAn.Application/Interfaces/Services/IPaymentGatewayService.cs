namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IPaymentGatewayService
{
    string GenerateTransactionCode(int hoaDonId);
    string GeneratePaymentUrl(int hoaDonId, decimal amount, string transactionCode);
}
