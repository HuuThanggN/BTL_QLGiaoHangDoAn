using System.Data;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _context;

    public InvoiceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<HoaDon> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        string? paymentMethod,
        string? status,
        int? donHangId,
        int? customerUserId,
        int? nhaHangId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.HoaDons
            .AsNoTracking()
            .Include(h => h.DonHang)
            .AsQueryable();

        if (customerUserId.HasValue)
        {
            query = query.Where(h => h.DonHang.NguoiDungId == customerUserId.Value);
        }

        if (nhaHangId.HasValue)
        {
            query = query.Where(h => h.DonHang.NhaHangId == nhaHangId.Value);
        }

        if (donHangId.HasValue)
        {
            query = query.Where(h => h.DonHangId == donHangId.Value);
        }

        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            query = query.Where(h => h.PhuongThucThanhToan == paymentMethod);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(h => h.TrangThaiThanhToan == status);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(h =>
                (h.MaGiaoDich != null && h.MaGiaoDich.Contains(keyword)) ||
                h.DonHang.TenNguoiNhan.Contains(keyword));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(h => h.HoaDonId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<HoaDon?> GetByIdWithDetailsAsync(
        int hoaDonId,
        CancellationToken cancellationToken = default)
        => await _context.HoaDons
            .Include(h => h.DonHang)
                .ThenInclude(d => d.NhaHang)
            .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

    public async Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ConfirmCodInTransactionAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var invoice = await _context.HoaDons
                .Include(h => h.DonHang)
                    .ThenInclude(d => d.GiaoHangs)
                        .ThenInclude(g => g.NguoiGiaoHang)
                .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

            if (invoice is null)
            {
                return (false, 404, "Không tìm thấy hóa đơn.", null);
            }

            if (invoice.PhuongThucThanhToan != PaymentMethods.COD)
            {
                return (false, 400, "Chỉ áp dụng xác nhận thu tiền COD cho hóa đơn có phương thức COD.", null);
            }

            if (invoice.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
            {
                return (false, 400, "Không thể xác nhận thanh toán cho đơn hàng đã hủy.", null);
            }

            var deliveredRecord = invoice.DonHang.GiaoHangs
                .FirstOrDefault(g => g.TrangThaiGiaoHang == DeliveryStatuses.Delivered);

            if (invoice.DonHang.TrangThaiDonHang != OrderStatuses.Completed || deliveredRecord is null)
            {
                return (false, 400, "Chỉ được xác nhận thu tiền COD sau khi đơn hàng đã giao thành công (Completed/Delivered).", null);
            }

            if (!isAdmin)
            {
                if (deliveredRecord.NguoiGiaoHang is null || deliveredRecord.NguoiGiaoHang.NguoiDungId != actorUserId)
                {
                    return (false, 403, "Chỉ Shipper đã giao đơn hàng này hoặc Admin mới được xác nhận thu tiền COD.", null);
                }
            }

            if (invoice.TrangThaiThanhToan == PaymentStatuses.Paid)
            {
                return (false, 409, "Hóa đơn COD này đã được xác nhận thanh toán trước đó.", null);
            }

            if (invoice.TrangThaiThanhToan != PaymentStatuses.Unpaid)
            {
                return (false, 400, $"Không thể xác nhận COD cho hóa đơn ở trạng thái '{invoice.TrangThaiThanhToan}'.", null);
            }

            var now = DateTime.UtcNow;
            invoice.TrangThaiThanhToan = PaymentStatuses.Paid;
            invoice.NgayThanhToan = now;

            await _context.NhatKyHeThongs.AddAsync(new NhatKyHeThong
            {
                NguoiDungId = actorUserId,
                HanhDong = "XAC_NHAN_COD",
                BangDuLieu = "HoaDon",
                KhoaBanGhi = invoice.HoaDonId.ToString(),
                MoTa = $"Xác nhận thu tiền COD hóa đơn #{invoice.HoaDonId} (Đơn #{invoice.DonHangId}), số tiền {invoice.TongTien:0.00}.",
                DiaChiIP = TrimIp(ipAddress),
                ThoiGian = now
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (true, 200, "Xác nhận thu tiền COD thành công.", invoice);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> InitiateOnlinePaymentInTransactionAsync(
        int hoaDonId,
        int customerUserId,
        Func<int, string> transactionCodeFactory,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var invoice = await _context.HoaDons
                .Include(h => h.DonHang)
                .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

            if (invoice is null)
            {
                return (false, 404, "Không tìm thấy hóa đơn.", null);
            }

            if (invoice.DonHang.NguoiDungId != customerUserId)
            {
                return (false, 403, "Bạn không có quyền thanh toán hóa đơn của người khác.", null);
            }

            if (invoice.PhuongThucThanhToan != PaymentMethods.Online)
            {
                return (false, 400, "Hóa đơn này không sử dụng phương thức thanh toán Online.", null);
            }

            if (invoice.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
            {
                return (false, 400, "Đơn hàng đã bị hủy, không thể thanh toán.", null);
            }

            if (invoice.TrangThaiThanhToan is PaymentStatuses.Paid or PaymentStatuses.RefundPending or PaymentStatuses.Refunded)
            {
                return (false, 409, $"Hóa đơn đang ở trạng thái '{invoice.TrangThaiThanhToan}', không thể thanh toán lại.", null);
            }

            // Chống tạo mã giao dịch trùng khi request lặp lại lúc Unpaid đã có mã giao dịch; chỉ tạo mới nếu chưa có hoặc retry sau Failed.
            if (string.IsNullOrWhiteSpace(invoice.MaGiaoDich) || invoice.TrangThaiThanhToan == PaymentStatuses.Failed)
            {
                invoice.MaGiaoDich = transactionCodeFactory(invoice.HoaDonId);
                invoice.TrangThaiThanhToan = PaymentStatuses.Unpaid;
                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return (true, 200, "Khởi tạo giao dịch thanh toán Online thành công.", invoice);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ApplySimulatedPaymentResultInTransactionAsync(
        int hoaDonId,
        int actorUserId,
        bool isAdmin,
        string maGiaoDich,
        bool isSuccess,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var invoice = await _context.HoaDons
                .Include(h => h.DonHang)
                .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

            if (invoice is null)
            {
                return (false, 404, "Không tìm thấy hóa đơn.", null);
            }

            if (!isAdmin && invoice.DonHang.NguoiDungId != actorUserId)
            {
                return (false, 403, "Bạn không có quyền xử lý giao dịch hóa đơn này.", null);
            }

            if (invoice.PhuongThucThanhToan != PaymentMethods.Online)
            {
                return (false, 400, "Chỉ hỗ trợ mô phỏng kết quả cho hóa đơn Online.", null);
            }

            if (invoice.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
            {
                return (false, 400, "Đơn hàng đã bị hủy, không thể xác nhận thanh toán.", null);
            }

            if (invoice.TrangThaiThanhToan == PaymentStatuses.Paid)
            {
                return (false, 409, "Hóa đơn đã được thanh toán trước đó.", null);
            }

            if (invoice.TrangThaiThanhToan is PaymentStatuses.RefundPending or PaymentStatuses.Refunded)
            {
                return (false, 409, $"Hóa đơn đang ở trạng thái '{invoice.TrangThaiThanhToan}'.", null);
            }

            if (string.IsNullOrWhiteSpace(invoice.MaGiaoDich) ||
                !string.Equals(invoice.MaGiaoDich, maGiaoDich, StringComparison.Ordinal))
            {
                return (false, 400, "Mã giao dịch không khớp hoặc chưa được khởi tạo từ hệ thống.", null);
            }

            var now = DateTime.UtcNow;
            if (isSuccess)
            {
                invoice.TrangThaiThanhToan = PaymentStatuses.Paid;
                invoice.NgayThanhToan = now;
            }
            else
            {
                invoice.TrangThaiThanhToan = PaymentStatuses.Failed;
            }

            await _context.NhatKyHeThongs.AddAsync(new NhatKyHeThong
            {
                NguoiDungId = actorUserId,
                HanhDong = isSuccess ? "THANH_TOAN_ONLINE_THANH_CONG" : "THANH_TOAN_ONLINE_THAT_BAI",
                BangDuLieu = "HoaDon",
                KhoaBanGhi = invoice.HoaDonId.ToString(),
                MoTa = $"Kết quả mô phỏng thanh toán Online mã {maGiaoDich}: {(isSuccess ? "Paid" : "Failed")}.",
                DiaChiIP = TrimIp(ipAddress),
                ThoiGian = now
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var msg = isSuccess ? "Thanh toán Online thành công." : "Thanh toán Online thất bại.";
            return (true, 200, msg, invoice);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> RequestRefundInTransactionAsync(
        int hoaDonId,
        int adminUserId,
        string? lyDo,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var invoice = await _context.HoaDons
                .Include(h => h.DonHang)
                .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

            if (invoice is null)
            {
                return (false, 404, "Không tìm thấy hóa đơn.", null);
            }

            if (invoice.TrangThaiThanhToan != PaymentStatuses.Paid)
            {
                return (false, 400, $"Chỉ có thể yêu cầu hoàn tiền cho hóa đơn ở trạng thái Paid (hiện tại: {invoice.TrangThaiThanhToan}).", null);
            }

            var now = DateTime.UtcNow;
            invoice.TrangThaiThanhToan = PaymentStatuses.RefundPending;

            await _context.NhatKyHeThongs.AddAsync(new NhatKyHeThong
            {
                NguoiDungId = adminUserId,
                HanhDong = "YEU_CAU_HOAN_TIEN",
                BangDuLieu = "HoaDon",
                KhoaBanGhi = invoice.HoaDonId.ToString(),
                MoTa = $"Admin yêu cầu hoàn tiền hóa đơn #{invoice.HoaDonId}. Lý do: {lyDo ?? "Không ghi chú"}.",
                DiaChiIP = TrimIp(ipAddress),
                ThoiGian = now
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (true, 200, "Đã chuyển hóa đơn sang trạng thái chờ hoàn tiền (RefundPending).", invoice);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(bool Success, int StatusCode, string Message, HoaDon? Invoice)> ApplySimulatedRefundResultInTransactionAsync(
        int hoaDonId,
        int adminUserId,
        bool isSuccess,
        string? ghiChu,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var invoice = await _context.HoaDons
                .Include(h => h.DonHang)
                .FirstOrDefaultAsync(h => h.HoaDonId == hoaDonId, cancellationToken);

            if (invoice is null)
            {
                return (false, 404, "Không tìm thấy hóa đơn.", null);
            }

            if (invoice.TrangThaiThanhToan != PaymentStatuses.RefundPending)
            {
                return (false, 400, $"Chỉ có thể xử lý kết quả hoàn tiền khi hóa đơn ở trạng thái RefundPending (hiện tại: {invoice.TrangThaiThanhToan}).", null);
            }

            var now = DateTime.UtcNow;
            if (isSuccess)
            {
                invoice.TrangThaiThanhToan = PaymentStatuses.Refunded;
                invoice.NgayHoanTien = now;
            }
            // Nếu hoàn tiền thất bại, giữ nguyên RefundPending và ghi nhật ký, tuyệt đối không giả mạo Refunded.

            await _context.NhatKyHeThongs.AddAsync(new NhatKyHeThong
            {
                NguoiDungId = adminUserId,
                HanhDong = isSuccess ? "HOAN_TIEN_THANH_CONG" : "HOAN_TIEN_THAT_BAI",
                BangDuLieu = "HoaDon",
                KhoaBanGhi = invoice.HoaDonId.ToString(),
                MoTa = $"Kết quả mô phỏng hoàn tiền hóa đơn #{invoice.HoaDonId}: {(isSuccess ? "Refunded" : "Thất bại, giữ RefundPending")}. {ghiChu}",
                DiaChiIP = TrimIp(ipAddress),
                ThoiGian = now
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var msg = isSuccess
                ? "Hoàn tiền thành công."
                : "Hoàn tiền thất bại, hóa đơn vẫn giữ trạng thái RefundPending để xử lý lại.";
            return (true, 200, msg, invoice);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static string? TrimIp(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) return null;
        var trimmed = ip.Trim();
        return trimmed.Length <= 45 ? trimmed : trimmed[..45];
    }
}
