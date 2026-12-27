using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Orders;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class OrderService : IOrderService
{
    private static readonly string[] ValidOrderStatuses =
    [
        OrderStatuses.Pending,
        OrderStatuses.Confirmed,
        OrderStatuses.Preparing,
        OrderStatuses.ReadyForPickup,
        OrderStatuses.Delivering,
        OrderStatuses.Completed,
        OrderStatuses.Cancelled
    ];

    private readonly IOrderRepository _orderRepository;
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService? _auditLogService;

    public OrderService(
        IOrderRepository orderRepository,
        IRestaurantRepository restaurantRepository,
        INotificationService notificationService,
        IAuditLogService? auditLogService = null)
    {
        _orderRepository = orderRepository;
        _restaurantRepository = restaurantRepository;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(
        CreateOrderRequest request,
        int customerUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return ServiceResult<OrderDetailDto>.Fail("Đơn hàng phải có ít nhất 1 món ăn.", 400);
        }

        if (request.Items.Any(i => i.SoLuong <= 0))
        {
            return ServiceResult<OrderDetailDto>.Fail("Số lượng mỗi món phải lớn hơn 0.", 400);
        }

        var paymentMethod = PaymentMethods.All.FirstOrDefault(
            m => string.Equals(m, request.PhuongThucThanhToan?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (paymentMethod is null)
        {
            return ServiceResult<OrderDetailDto>.Fail(
                "Phương thức thanh toán không hợp lệ. Chỉ chấp nhận COD hoặc Online.",
                400);
        }

        var restaurant = await _restaurantRepository.GetByIdAsync(request.NhaHangId, cancellationToken);
        if (restaurant is null)
        {
            return ServiceResult<OrderDetailDto>.Fail("Không tìm thấy nhà hàng.", 404);
        }

        if (!restaurant.TrangThai)
        {
            return ServiceResult<OrderDetailDto>.Fail("Nhà hàng hiện ngừng hoạt động, không thể đặt món.", 400);
        }

        var groupedItems = request.Items
            .GroupBy(i => i.MonAnId)
            .Select(g => new { MonAnId = g.Key, SoLuong = g.Sum(x => x.SoLuong) })
            .ToList();

        var requestedIds = groupedItems.Select(x => x.MonAnId).ToList();
        var foods = await _orderRepository.GetFoodsForOrderAsync(requestedIds, cancellationToken);
        var foodMap = foods.ToDictionary(f => f.MonAnId);

        var orderDetails = new List<ChiTietDonHang>();
        decimal tongTienMonAn = 0m;

        foreach (var reqItem in groupedItems)
        {
            if (!foodMap.TryGetValue(reqItem.MonAnId, out var food))
            {
                return ServiceResult<OrderDetailDto>.Fail(
                    $"Món ăn ID={reqItem.MonAnId} không tồn tại hoặc đã bị xóa.",
                    400);
            }

            if (food.ThucDon is null || food.ThucDon.IsDeleted ||
                food.DanhMucMonAn is null || food.DanhMucMonAn.IsDeleted)
            {
                return ServiceResult<OrderDetailDto>.Fail(
                    $"Món ăn '{food.TenMonAn}' thuộc thực đơn hoặc danh mục không còn tồn tại.",
                    400);
            }

            if (food.ThucDon.NhaHangId != restaurant.NhaHangId)
            {
                return ServiceResult<OrderDetailDto>.Fail(
                    $"Món ăn '{food.TenMonAn}' không thuộc nhà hàng đã chọn.",
                    400);
            }

            if (!food.TrangThai || !food.ThucDon.TrangThai || !food.DanhMucMonAn.TrangThai)
            {
                return ServiceResult<OrderDetailDto>.Fail(
                    $"Món ăn '{food.TenMonAn}' hiện đã ngừng kinh doanh.",
                    400);
            }

            var thanhTien = food.DonGia * reqItem.SoLuong;
            tongTienMonAn += thanhTien;

            orderDetails.Add(new ChiTietDonHang
            {
                MonAnId = food.MonAnId,
                TenMonAn = food.TenMonAn,
                DonGia = food.DonGia,
                SoLuong = reqItem.SoLuong,
                ThanhTien = thanhTien
            });
        }

        var phiGiaoHang = OrderDefaults.DefaultShippingFee;
        var donHang = new DonHang
        {
            NguoiDungId = customerUserId,
            NhaHangId = restaurant.NhaHangId,
            DiaChiGiaoHang = request.DiaChiGiaoHang.Trim(),
            TenNguoiNhan = request.TenNguoiNhan.Trim(),
            SoDienThoaiNhan = request.SoDienThoaiNhan.Trim(),
            TongTienMonAn = tongTienMonAn,
            PhiGiaoHang = phiGiaoHang,
            TongTien = tongTienMonAn + phiGiaoHang,
            TrangThaiDonHang = OrderStatuses.Pending,
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim(),
            NgayDat = DateTime.UtcNow
        };

        var hoaDon = new HoaDon
        {
            PhuongThucThanhToan = paymentMethod,
            TrangThaiThanhToan = PaymentStatuses.Unpaid,
            TongTien = donHang.TongTien,
            MaGiaoDich = null,
            NgayThanhToan = null,
            NgayHoanTien = null
        };

        var created = await _orderRepository.CreateOrderWithItemsAsync(donHang, orderDetails, hoaDon, cancellationToken);
        created.NhaHang = restaurant;

        await _notificationService.EnqueueNotificationAsync(
            restaurant.NguoiDungId,
            $"Đơn hàng mới #{created.DonHangId}",
            $"Nhà hàng vừa nhận đơn hàng mới #{created.DonHangId} với tổng tiền {created.TongTien:N0} VNĐ.",
            "ORDER_CREATED",
            cancellationToken);

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(created), "Đặt hàng thành công.", 201);
    }

    public async Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(
        OrderQueryParameters query,
        int customerUserId,
        CancellationToken cancellationToken = default)
    {
        var validStatus = NormalizeFilterStatus(query.Status);
        if (validStatus.Invalid)
        {
            return ServiceResult<PagedResult<OrderSummaryDto>>.Fail("Trạng thái lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _orderRepository.GetPagedAsync(
            customerUserId, null, validStatus.Value, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<OrderSummaryDto>>.Ok(new PagedResult<OrderSummaryDto>
        {
            Items = items.Select(MapToSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách đơn hàng của bạn thành công.");
    }

    public async Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetRestaurantOrdersAsync(
        OrderQueryParameters query,
        int restaurantUserId,
        CancellationToken cancellationToken = default)
    {
        var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(restaurantUserId, cancellationToken);
        if (myRestaurant is null)
        {
            return ServiceResult<PagedResult<OrderSummaryDto>>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
        }

        var validStatus = NormalizeFilterStatus(query.Status);
        if (validStatus.Invalid)
        {
            return ServiceResult<PagedResult<OrderSummaryDto>>.Fail("Trạng thái lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _orderRepository.GetPagedAsync(
            null, myRestaurant.NhaHangId, validStatus.Value, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<OrderSummaryDto>>.Ok(new PagedResult<OrderSummaryDto>
        {
            Items = items.Select(MapToSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách đơn hàng của nhà hàng thành công.");
    }

    public async Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetAllOrdersAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var validStatus = NormalizeFilterStatus(query.Status);
        if (validStatus.Invalid)
        {
            return ServiceResult<PagedResult<OrderSummaryDto>>.Fail("Trạng thái lọc không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _orderRepository.GetPagedAsync(
            query.NguoiDungId, query.NhaHangId, validStatus.Value, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<OrderSummaryDto>>.Ok(new PagedResult<OrderSummaryDto>
        {
            Items = items.Select(MapToSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách toàn bộ đơn hàng thành công.");
    }

    public async Task<ServiceResult<OrderDetailDto>> GetOrderByIdAsync(
        int donHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var donHang = await _orderRepository.GetByIdWithDetailsAsync(donHangId, cancellationToken);
        if (donHang is null)
        {
            return ServiceResult<OrderDetailDto>.Fail("Không tìm thấy đơn hàng.", 404);
        }

        if (string.Equals(role, AppRoles.Customer, StringComparison.Ordinal))
        {
            if (donHang.NguoiDungId != currentUserId)
            {
                return ServiceResult<OrderDetailDto>.Fail("Bạn không có quyền xem đơn hàng của người khác.", 403);
            }
        }
        else if (string.Equals(role, AppRoles.Restaurant, StringComparison.Ordinal))
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || donHang.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<OrderDetailDto>.Fail("Bạn không có quyền xem đơn hàng của nhà hàng khác.", 403);
            }
        }

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(donHang), "Lấy chi tiết đơn hàng thành công.");
    }

    public async Task<ServiceResult<OrderDetailDto>> CancelOrderAsync(
        int donHangId,
        int customerUserId,
        CancellationToken cancellationToken = default)
    {
        var donHang = await _orderRepository.GetByIdWithDetailsAsync(donHangId, cancellationToken);
        if (donHang is null)
        {
            return ServiceResult<OrderDetailDto>.Fail("Không tìm thấy đơn hàng.", 404);
        }

        if (donHang.NguoiDungId != customerUserId)
        {
            return ServiceResult<OrderDetailDto>.Fail("Bạn không có quyền hủy đơn hàng của người khác.", 403);
        }

        if (!string.Equals(donHang.TrangThaiDonHang, OrderStatuses.Pending, StringComparison.Ordinal))
        {
            return ServiceResult<OrderDetailDto>.Fail(
                "Chỉ có thể hủy đơn hàng khi đang ở trạng thái Pending.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(donHang);

        donHang.TrangThaiDonHang = OrderStatuses.Cancelled;
        donHang.NgayCapNhat = DateTime.UtcNow;

        await _orderRepository.UpdateAsync(donHang, cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                customerUserId, "HUY_DON_HANG", "DonHang", donHang.DonHangId.ToString(),
                $"Khách hàng hủy đơn hàng #{donHang.DonHangId}.", oldSnapshot, donHang, null, cancellationToken);
        }

        if (donHang.NhaHang is not null)
        {
            await _notificationService.EnqueueNotificationAsync(
                donHang.NhaHang.NguoiDungId,
                $"Đơn hàng #{donHang.DonHangId} đã bị hủy",
                $"Khách hàng đã hủy đơn hàng #{donHang.DonHangId}.",
                "ORDER_CANCELLED",
                cancellationToken);
        }

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(donHang), "Hủy đơn hàng thành công.");
    }

    public async Task<ServiceResult<OrderDetailDto>> ConfirmOrderAsync(
        int donHangId,
        int restaurantUserId,
        CancellationToken cancellationToken = default)
    {
        var authCheck = await LoadAndVerifyRestaurantOrderAsync(donHangId, restaurantUserId, cancellationToken);
        if (!authCheck.Success || authCheck.Data is null)
        {
            return ServiceResult<OrderDetailDto>.Fail(authCheck.Message, authCheck.StatusCode);
        }

        var donHang = authCheck.Data;
        if (!string.Equals(donHang.TrangThaiDonHang, OrderStatuses.Pending, StringComparison.Ordinal))
        {
            return ServiceResult<OrderDetailDto>.Fail(
                "Chỉ có thể xác nhận đơn hàng đang ở trạng thái Pending.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(donHang);

        donHang.TrangThaiDonHang = OrderStatuses.Confirmed;
        donHang.NgayCapNhat = DateTime.UtcNow;

        await _orderRepository.ConfirmOrderWithDeliveryAsync(donHang, cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                restaurantUserId, "XAC_NHAN_DON_HANG", "DonHang", donHang.DonHangId.ToString(),
                $"Nhà hàng xác nhận đơn hàng #{donHang.DonHangId}.", oldSnapshot, donHang, null, cancellationToken);
        }

        await _notificationService.EnqueueNotificationAsync(
            donHang.NguoiDungId,
            $"Đơn hàng #{donHang.DonHangId} đã được xác nhận",
            $"Nhà hàng đã xác nhận đơn hàng #{donHang.DonHangId} của bạn.",
            "ORDER_CONFIRMED",
            cancellationToken);

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(donHang), "Xác nhận đơn hàng thành công.");
    }

    public async Task<ServiceResult<OrderDetailDto>> RejectOrderAsync(
        int donHangId,
        RejectOrderRequest? request,
        int restaurantUserId,
        CancellationToken cancellationToken = default)
    {
        var authCheck = await LoadAndVerifyRestaurantOrderAsync(donHangId, restaurantUserId, cancellationToken);
        if (!authCheck.Success || authCheck.Data is null)
        {
            return ServiceResult<OrderDetailDto>.Fail(authCheck.Message, authCheck.StatusCode);
        }

        var donHang = authCheck.Data;
        if (!string.Equals(donHang.TrangThaiDonHang, OrderStatuses.Pending, StringComparison.Ordinal))
        {
            return ServiceResult<OrderDetailDto>.Fail(
                "Chỉ có thể từ chối đơn hàng đang ở trạng thái Pending.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(donHang);

        donHang.TrangThaiDonHang = OrderStatuses.Cancelled;
        if (!string.IsNullOrWhiteSpace(request?.LyDo))
        {
            var reasonNote = $"[Từ chối: {request.LyDo.Trim()}]";
            var combined = string.IsNullOrWhiteSpace(donHang.GhiChu)
                ? reasonNote
                : $"{donHang.GhiChu} {reasonNote}";
            donHang.GhiChu = combined.Length <= 500 ? combined : combined[..500];
        }
        donHang.NgayCapNhat = DateTime.UtcNow;

        await _orderRepository.UpdateAsync(donHang, cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                restaurantUserId, "TU_CHOI_DON_HANG", "DonHang", donHang.DonHangId.ToString(),
                $"Nhà hàng từ chối đơn hàng #{donHang.DonHangId}.", oldSnapshot, donHang, null, cancellationToken);
        }

        await _notificationService.EnqueueNotificationAsync(
            donHang.NguoiDungId,
            $"Đơn hàng #{donHang.DonHangId} bị từ chối",
            string.IsNullOrWhiteSpace(request?.LyDo)
                ? $"Nhà hàng đã từ chối đơn hàng #{donHang.DonHangId}."
                : $"Nhà hàng đã từ chối đơn hàng #{donHang.DonHangId}. Lý do: {request.LyDo.Trim()}.",
            "ORDER_REJECTED",
            cancellationToken);

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(donHang), "Đã từ chối đơn hàng.");
    }

    public async Task<ServiceResult<OrderDetailDto>> UpdateRestaurantOrderStatusAsync(
        int donHangId,
        UpdateOrderStatusRequest request,
        int restaurantUserId,
        CancellationToken cancellationToken = default)
    {
        var authCheck = await LoadAndVerifyRestaurantOrderAsync(donHangId, restaurantUserId, cancellationToken);
        if (!authCheck.Success || authCheck.Data is null)
        {
            return ServiceResult<OrderDetailDto>.Fail(authCheck.Message, authCheck.StatusCode);
        }

        var donHang = authCheck.Data;
        var targetStatus = request.TrangThaiDonHang?.Trim();

        var isValidTransition =
            (donHang.TrangThaiDonHang == OrderStatuses.Confirmed && targetStatus == OrderStatuses.Preparing) ||
            (donHang.TrangThaiDonHang == OrderStatuses.Preparing && targetStatus == OrderStatuses.ReadyForPickup);

        if (!isValidTransition)
        {
            return ServiceResult<OrderDetailDto>.Fail(
                $"Chuyển trạng thái không hợp lệ từ '{donHang.TrangThaiDonHang}' sang '{targetStatus}'. Nhà hàng chỉ được chuyển Confirmed -> Preparing -> ReadyForPickup.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(donHang);

        donHang.TrangThaiDonHang = targetStatus!;
        donHang.NgayCapNhat = DateTime.UtcNow;

        await _orderRepository.UpdateAsync(donHang, cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                restaurantUserId, "CAP_NHAT_TRANG_THAI_DON_HANG", "DonHang", donHang.DonHangId.ToString(),
                $"Đơn hàng #{donHang.DonHangId} chuyển trạng thái sang {donHang.TrangThaiDonHang}.",
                oldSnapshot, donHang, null, cancellationToken);
        }

        await _notificationService.EnqueueNotificationAsync(
            donHang.NguoiDungId,
            $"Cập nhật đơn hàng #{donHang.DonHangId}",
            $"Đơn hàng #{donHang.DonHangId} đã chuyển sang trạng thái {donHang.TrangThaiDonHang}.",
            "ORDER_STATUS_UPDATED",
            cancellationToken);

        return ServiceResult<OrderDetailDto>.Ok(MapToDetailDto(donHang), "Cập nhật trạng thái đơn hàng thành công.");
    }

    private async Task<ServiceResult<DonHang>> LoadAndVerifyRestaurantOrderAsync(
        int donHangId,
        int restaurantUserId,
        CancellationToken cancellationToken)
    {
        var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(restaurantUserId, cancellationToken);
        if (myRestaurant is null)
        {
            return ServiceResult<DonHang>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
        }

        var donHang = await _orderRepository.GetByIdWithDetailsAsync(donHangId, cancellationToken);
        if (donHang is null)
        {
            return ServiceResult<DonHang>.Fail("Không tìm thấy đơn hàng.", 404);
        }

        if (donHang.NhaHangId != myRestaurant.NhaHangId)
        {
            return ServiceResult<DonHang>.Fail("Bạn không có quyền xử lý đơn hàng của nhà hàng khác.", 403);
        }

        return ServiceResult<DonHang>.Ok(donHang);
    }

    private static (bool Invalid, string? Value) NormalizeFilterStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return (false, null);
        }

        var match = ValidOrderStatuses.FirstOrDefault(
            s => string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase));

        return match is null ? (true, null) : (false, match);
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => pageSize
        };
        return (p, ps);
    }

    private static OrderSummaryDto MapToSummaryDto(DonHang entity) => new()
    {
        DonHangId = entity.DonHangId,
        NguoiDungId = entity.NguoiDungId,
        NhaHangId = entity.NhaHangId,
        TenNhaHang = entity.NhaHang?.TenNhaHang ?? string.Empty,
        TenNguoiNhan = entity.TenNguoiNhan,
        TongTienMonAn = entity.TongTienMonAn,
        PhiGiaoHang = entity.PhiGiaoHang,
        TongTien = entity.TongTien,
        TrangThaiDonHang = entity.TrangThaiDonHang,
        NgayDat = entity.NgayDat
    };

    private static OrderDetailDto MapToDetailDto(DonHang entity) => new()
    {
        DonHangId = entity.DonHangId,
        NguoiDungId = entity.NguoiDungId,
        NhaHangId = entity.NhaHangId,
        TenNhaHang = entity.NhaHang?.TenNhaHang ?? string.Empty,
        DiaChiGiaoHang = entity.DiaChiGiaoHang,
        TenNguoiNhan = entity.TenNguoiNhan,
        SoDienThoaiNhan = entity.SoDienThoaiNhan,
        TongTienMonAn = entity.TongTienMonAn,
        PhiGiaoHang = entity.PhiGiaoHang,
        TongTien = entity.TongTien,
        TrangThaiDonHang = entity.TrangThaiDonHang,
        GhiChu = entity.GhiChu,
        NgayDat = entity.NgayDat,
        NgayCapNhat = entity.NgayCapNhat,
        Items = entity.ChiTietDonHangs.Select(i => new OrderItemDto
        {
            ChiTietDonHangId = i.ChiTietDonHangId,
            MonAnId = i.MonAnId,
            TenMonAn = i.TenMonAn,
            DonGia = i.DonGia,
            SoLuong = i.SoLuong,
            ThanhTien = i.ThanhTien
        }).ToList()
    };
}
