using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Admin;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Repositories;

public class AdminReportRepository : IAdminReportRepository
{
    private readonly AppDbContext _context;

    public AdminReportRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var todayStart = DateTime.UtcNow.Date;
        var tomorrowStart = todayStart.AddDays(1);
        var monthStart = new DateTime(todayStart.Year, todayStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = monthStart.AddMonths(1);

        var tongNguoiDung = await _context.NguoiDungs.AsNoTracking().CountAsync(cancellationToken);
        var tongNhaHang = await _context.NhaHangs.AsNoTracking().CountAsync(cancellationToken);
        var tongShipper = await _context.NguoiGiaoHangs.AsNoTracking().CountAsync(cancellationToken);

        var orderStatusCounts = await _context.DonHangs
            .AsNoTracking()
            .GroupBy(d => d.TrangThaiDonHang)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountStatus(string s) => orderStatusCounts.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var tongDonHang = orderStatusCounts.Sum(x => x.Count);
        var donChoXuLy = CountStatus(OrderStatuses.Pending);
        var donDangChuanBi = CountStatus(OrderStatuses.Confirmed) + CountStatus(OrderStatuses.Preparing) + CountStatus(OrderStatuses.ReadyForPickup);
        var donDangGiao = CountStatus(OrderStatuses.Delivering);
        var donHoanThanh = CountStatus(OrderStatuses.Completed);
        var donDaHuy = CountStatus(OrderStatuses.Cancelled);

        // Chỉ tính hóa đơn Paid và đơn hàng không bị Cancelled (loại trừ Unpaid, Failed, RefundPending, Refunded).
        var validInvoices = await _context.HoaDons
            .AsNoTracking()
            .Include(h => h.DonHang)
            .Where(h => h.TrangThaiThanhToan == PaymentStatuses.Paid &&
                        h.DonHang.TrangThaiDonHang != OrderStatuses.Cancelled)
            .Select(h => new
            {
                h.PhuongThucThanhToan,
                h.TongTien,
                NgayHieuLuc = h.NgayThanhToan ?? h.DonHang.NgayDat
            })
            .ToListAsync(cancellationToken);

        var doanhThuCOD = validInvoices.Where(x => x.PhuongThucThanhToan == PaymentMethods.COD).Sum(x => x.TongTien);
        var doanhThuOnline = validInvoices.Where(x => x.PhuongThucThanhToan == PaymentMethods.Online).Sum(x => x.TongTien);
        var tongDoanhThu = doanhThuCOD + doanhThuOnline;
        var doanhThuHomNay = validInvoices
            .Where(x => x.NgayHieuLuc >= todayStart && x.NgayHieuLuc < tomorrowStart)
            .Sum(x => x.TongTien);
        var doanhThuThangNay = validInvoices
            .Where(x => x.NgayHieuLuc >= monthStart && x.NgayHieuLuc < nextMonthStart)
            .Sum(x => x.TongTien);

        return new DashboardDto
        {
            TongNguoiDung = tongNguoiDung,
            TongNhaHang = tongNhaHang,
            TongShipper = tongShipper,
            TongDonHang = tongDonHang,
            DonChoXuLy = donChoXuLy,
            DonDangChuanBi = donDangChuanBi,
            DonDangGiao = donDangGiao,
            DonHoanThanh = donHoanThanh,
            DonDaHuy = donDaHuy,
            TongDoanhThu = tongDoanhThu,
            DoanhThuCOD = doanhThuCOD,
            DoanhThuOnline = doanhThuOnline,
            DoanhThuHomNay = doanhThuHomNay,
            DoanhThuThangNay = doanhThuThangNay
        };
    }

    public async Task<RevenueReportDto> GetRevenueReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string groupBy,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _context.HoaDons
            .AsNoTracking()
            .Include(h => h.DonHang)
            .AsQueryable();

        if (nhaHangId.HasValue)
        {
            baseQuery = baseQuery.Where(h => h.DonHang.NhaHangId == nhaHangId.Value);
        }

        var allInvoices = await baseQuery
            .Select(h => new
            {
                h.PhuongThucThanhToan,
                h.TrangThaiThanhToan,
                TrangThaiDonHang = h.DonHang.TrangThaiDonHang,
                h.TongTien,
                NgayHieuLuc = h.NgayThanhToan ?? h.DonHang.NgayDat
            })
            .ToListAsync(cancellationToken);

        var filtered = allInvoices.Where(x =>
            (!fromDate.HasValue || x.NgayHieuLuc >= fromDate.Value) &&
            (!toDate.HasValue || x.NgayHieuLuc <= toDate.Value)).ToList();

        var refundedCount = filtered.Count(x =>
            x.TrangThaiThanhToan is PaymentStatuses.Refunded or PaymentStatuses.RefundPending);

        var validPaid = filtered
            .Where(x => x.TrangThaiThanhToan == PaymentStatuses.Paid &&
                        x.TrangThaiDonHang != OrderStatuses.Cancelled)
            .ToList();

        var grouped = validPaid
            .GroupBy(x => groupBy == "month"
                ? x.NgayHieuLuc.ToString("yyyy-MM")
                : x.NgayHieuLuc.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .Select(g => new RevenuePeriodItemDto
            {
                KyThongKe = g.Key,
                SoHoaDonHopLe = g.Count(),
                DoanhThuCOD = g.Where(x => x.PhuongThucThanhToan == PaymentMethods.COD).Sum(x => x.TongTien),
                DoanhThuOnline = g.Where(x => x.PhuongThucThanhToan == PaymentMethods.Online).Sum(x => x.TongTien),
                TongDoanhThu = g.Sum(x => x.TongTien)
            })
            .ToList();

        var totalCOD = validPaid.Where(x => x.PhuongThucThanhToan == PaymentMethods.COD).Sum(x => x.TongTien);
        var totalOnline = validPaid.Where(x => x.PhuongThucThanhToan == PaymentMethods.Online).Sum(x => x.TongTien);

        return new RevenueReportDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy,
            TongHoaDonHopLe = validPaid.Count,
            SoHoaDonHoanTien = refundedCount,
            DoanhThuCOD = totalCOD,
            DoanhThuOnline = totalOnline,
            TongDoanhThu = totalCOD + totalOnline,
            ChiTietTheoKy = grouped
        };
    }

    public async Task<OrderReportDto> GetOrderReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.NhaHang)
            .Include(d => d.HoaDon)
            .AsQueryable();

        if (fromDate.HasValue) query = query.Where(d => d.NgayDat >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(d => d.NgayDat <= toDate.Value);
        if (nhaHangId.HasValue) query = query.Where(d => d.NhaHangId == nhaHangId.Value);

        var statusBreakdown = await query
            .GroupBy(d => d.TrangThaiDonHang)
            .Select(g => new OrderStatusCountDto { TrangThai = g.Key, SoLuong = g.Count() })
            .ToListAsync(cancellationToken);

        var totalOrders = statusBreakdown.Sum(x => x.SoLuong);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(d => d.TrangThaiDonHang == status);
        }

        var filteredCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new OrderReportRowDto
            {
                DonHangId = d.DonHangId,
                TenNhaHang = d.NhaHang.TenNhaHang,
                TenNguoiNhan = d.TenNguoiNhan,
                TrangThaiDonHang = d.TrangThaiDonHang,
                PhuongThucThanhToan = d.HoaDon != null ? d.HoaDon.PhuongThucThanhToan : "N/A",
                TrangThaiThanhToan = d.HoaDon != null ? d.HoaDon.TrangThaiThanhToan : "N/A",
                TongTien = d.TongTien,
                NgayDat = d.NgayDat
            })
            .ToListAsync(cancellationToken);

        return new OrderReportDto
        {
            TongDonHang = totalOrders,
            ThongKeTrangThai = statusBreakdown,
            Items = items,
            TotalCount = filteredCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<(IReadOnlyList<RestaurantReportItemDto> Items, int TotalCount)> GetRestaurantReportPagedAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var restaurants = await _context.NhaHangs
            .AsNoTracking()
            .OrderBy(n => n.NhaHangId)
            .Select(n => new { n.NhaHangId, n.TenNhaHang })
            .ToListAsync(cancellationToken);

        var ordersQuery = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.HoaDon)
            .AsQueryable();

        if (fromDate.HasValue) ordersQuery = ordersQuery.Where(d => d.NgayDat >= fromDate.Value);
        if (toDate.HasValue) ordersQuery = ordersQuery.Where(d => d.NgayDat <= toDate.Value);

        var orders = await ordersQuery
            .Select(d => new
            {
                d.NhaHangId,
                d.TrangThaiDonHang,
                PaymentMethod = d.HoaDon != null ? d.HoaDon.PhuongThucThanhToan : null,
                PaymentStatus = d.HoaDon != null ? d.HoaDon.TrangThaiThanhToan : null,
                InvoiceAmount = d.HoaDon != null ? d.HoaDon.TongTien : 0m
            })
            .ToListAsync(cancellationToken);

        var ordersByRest = orders.GroupBy(o => o.NhaHangId).ToDictionary(g => g.Key, g => g.ToList());

        var allStats = restaurants.Select(r =>
        {
            ordersByRest.TryGetValue(r.NhaHangId, out var list);
            list ??= new();

            var validPaid = list.Where(x =>
                x.PaymentStatus == PaymentStatuses.Paid &&
                x.TrangThaiDonHang != OrderStatuses.Cancelled).ToList();

            var cod = validPaid.Where(x => x.PaymentMethod == PaymentMethods.COD).Sum(x => x.InvoiceAmount);
            var online = validPaid.Where(x => x.PaymentMethod == PaymentMethods.Online).Sum(x => x.InvoiceAmount);

            return new RestaurantReportItemDto
            {
                NhaHangId = r.NhaHangId,
                TenNhaHang = r.TenNhaHang,
                TongDonHang = list.Count,
                DonHoanThanh = list.Count(x => x.TrangThaiDonHang == OrderStatuses.Completed),
                DonDaHuy = list.Count(x => x.TrangThaiDonHang == OrderStatuses.Cancelled),
                DoanhThuCOD = cod,
                DoanhThuOnline = online,
                TongDoanhThu = cod + online
            };
        })
        .OrderByDescending(x => x.TongDoanhThu)
        .ThenBy(x => x.NhaHangId)
        .ToList();

        var totalCount = allStats.Count;
        var paged = allStats.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (paged, totalCount);
    }

    public async Task<CompletedOrderReportDto> GetCompletedOrdersReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        string? paymentMethod,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.NhaHang)
            .Include(d => d.HoaDon)
            .Where(d => d.TrangThaiDonHang == OrderStatuses.Completed);

        if (fromDate.HasValue) query = query.Where(d => d.NgayDat >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(d => d.NgayDat <= toDate.Value);
        if (nhaHangId.HasValue) query = query.Where(d => d.NhaHangId == nhaHangId.Value);
        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            query = query.Where(d => d.HoaDon != null && d.HoaDon.PhuongThucThanhToan == paymentMethod);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var validRevenue = await query
            .Where(d => d.HoaDon != null && d.HoaDon.TrangThaiThanhToan == PaymentStatuses.Paid)
            .SumAsync(d => (decimal?)d.HoaDon!.TongTien, cancellationToken) ?? 0m;

        var items = await query
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new OrderReportRowDto
            {
                DonHangId = d.DonHangId,
                TenNhaHang = d.NhaHang.TenNhaHang,
                TenNguoiNhan = d.TenNguoiNhan,
                TrangThaiDonHang = d.TrangThaiDonHang,
                PhuongThucThanhToan = d.HoaDon != null ? d.HoaDon.PhuongThucThanhToan : "N/A",
                TrangThaiThanhToan = d.HoaDon != null ? d.HoaDon.TrangThaiThanhToan : "N/A",
                TongTien = d.TongTien,
                NgayDat = d.NgayDat
            })
            .ToListAsync(cancellationToken);

        return new CompletedOrderReportDto
        {
            TongDonHoanThanh = totalCount,
            TongDoanhThuHopLe = validRevenue,
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<IReadOnlyList<OrderReportRowDto>> GetOrdersForExportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaHangId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.NhaHang)
            .Include(d => d.HoaDon)
            .AsQueryable();

        if (fromDate.HasValue) query = query.Where(d => d.NgayDat >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(d => d.NgayDat <= toDate.Value);
        if (nhaHangId.HasValue) query = query.Where(d => d.NhaHangId == nhaHangId.Value);

        return await query
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .Take(2000)
            .Select(d => new OrderReportRowDto
            {
                DonHangId = d.DonHangId,
                TenNhaHang = d.NhaHang.TenNhaHang,
                TenNguoiNhan = d.TenNguoiNhan,
                TrangThaiDonHang = d.TrangThaiDonHang,
                PhuongThucThanhToan = d.HoaDon != null ? d.HoaDon.PhuongThucThanhToan : "N/A",
                TrangThaiThanhToan = d.HoaDon != null ? d.HoaDon.TrangThaiThanhToan : "N/A",
                TongTien = d.TongTien,
                NgayDat = d.NgayDat
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetAuditLogsPagedAsync(
        AuditLogQueryParameters query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = _context.NhatKyHeThongs
            .AsNoTracking()
            .Include(n => n.NguoiDung)
            .AsQueryable();

        if (query.NguoiDungId.HasValue)
            q = q.Where(n => n.NguoiDungId == query.NguoiDungId.Value);

        if (!string.IsNullOrWhiteSpace(query.HanhDong))
            q = q.Where(n => n.HanhDong.Contains(query.HanhDong.Trim()));

        if (!string.IsNullOrWhiteSpace(query.BangDuLieu))
            q = q.Where(n => n.BangDuLieu != null && n.BangDuLieu.Contains(query.BangDuLieu.Trim()));

        if (query.FromDate.HasValue)
            q = q.Where(n => n.ThoiGian >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(n => n.ThoiGian <= query.ToDate.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(n => n.ThoiGian)
            .ThenByDescending(n => n.NhatKyHeThongId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetDataVersionsPagedAsync(
        DataVersionQueryParameters query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = _context.NhatKyHeThongs
            .AsNoTracking()
            .Include(n => n.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.BangDuLieu))
        {
            var table = query.BangDuLieu.Trim();
            q = q.Where(n => n.BangDuLieu != null && n.BangDuLieu.ToLower() == table.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(query.KhoaBanGhi))
        {
            var key = query.KhoaBanGhi.Trim();
            q = q.Where(n => n.KhoaBanGhi != null && n.KhoaBanGhi == key);
        }

        if (query.NguoiDungId.HasValue)
            q = q.Where(n => n.NguoiDungId == query.NguoiDungId.Value);

        if (!string.IsNullOrWhiteSpace(query.HanhDong))
            q = q.Where(n => n.HanhDong.Contains(query.HanhDong.Trim()));

        if (query.FromDate.HasValue)
            q = q.Where(n => n.ThoiGian >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(n => n.ThoiGian <= query.ToDate.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(n => n.ThoiGian)
            .ThenByDescending(n => n.NhatKyHeThongId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<NhatKyHeThong> Items, int TotalCount)> GetRecordTimelinePagedAsync(
        string bangDuLieu,
        string khoaBanGhi,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var table = bangDuLieu.Trim().ToLower();
        var key = khoaBanGhi.Trim();

        var q = _context.NhatKyHeThongs
            .AsNoTracking()
            .Include(n => n.NguoiDung)
            .Where(n => n.BangDuLieu != null && n.BangDuLieu.ToLower() == table && n.KhoaBanGhi == key);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(n => n.ThoiGian)
            .ThenByDescending(n => n.NhatKyHeThongId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAuditLogAsync(NhatKyHeThong log, CancellationToken cancellationToken = default)
    {
        await _context.NhatKyHeThongs.AddAsync(log, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
