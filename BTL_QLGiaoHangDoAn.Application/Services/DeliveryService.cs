using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Deliveries;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class DeliveryService : IDeliveryService
{
    private readonly IDeliveryRepository _deliveryRepository;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;

    public DeliveryService(
        IDeliveryRepository deliveryRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService)
    {
        _deliveryRepository = deliveryRepository;
        _userRepository = userRepository;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
    }

    public async Task<ServiceResult<PagedResult<DeliveryDto>>> GetAllDeliveriesAsync(
        DeliveryQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var validStatus = NormalizeFilterStatus(query.Status);
        if (validStatus.Invalid)
        {
            return ServiceResult<PagedResult<DeliveryDto>>.Fail("Trạng thái lọc giao hàng không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _deliveryRepository.GetPagedAsync(
            validStatus.Value, query.DonHangId, query.NguoiGiaoHangId, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<DeliveryDto>>.Ok(new PagedResult<DeliveryDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách lượt giao hàng thành công.");
    }

    public async Task<ServiceResult<PagedResult<DeliveryDto>>> GetMyDeliveriesAsync(
        DeliveryQueryParameters query,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        var shipper = await _deliveryRepository.GetShipperByUserIdWithUserAsync(shipperUserId, cancellationToken);
        if (shipper is null)
        {
            return ServiceResult<PagedResult<DeliveryDto>>.Fail("Tài khoản chưa có hồ sơ người giao hàng.", 404);
        }

        var validStatus = NormalizeFilterStatus(query.Status);
        if (validStatus.Invalid)
        {
            return ServiceResult<PagedResult<DeliveryDto>>.Fail("Trạng thái lọc giao hàng không hợp lệ.", 400);
        }

        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var (items, totalCount) = await _deliveryRepository.GetPagedAsync(
            validStatus.Value, query.DonHangId, shipper.NguoiGiaoHangId, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<DeliveryDto>>.Ok(new PagedResult<DeliveryDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách lượt giao hàng của bạn thành công.");
    }

    public async Task<ServiceResult<DeliveryDto>> GetDeliveryByIdAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var delivery = await _deliveryRepository.GetByIdWithDetailsAsync(giaoHangId, cancellationToken);
        if (delivery is null)
        {
            return ServiceResult<DeliveryDto>.Fail("Không tìm thấy lượt giao hàng.", 404);
        }

        if (!CanViewDelivery(delivery, currentUserId, role))
        {
            return ServiceResult<DeliveryDto>.Fail("Bạn không có quyền xem lượt giao hàng này.", 403);
        }

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Lấy chi tiết lượt giao hàng thành công.");
    }

    public async Task<ServiceResult<DeliveryDto>> AssignShipperAsync(
        int giaoHangId,
        AssignShipperRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NguoiGiaoHangId is null && request.NguoiDungId is null)
        {
            return ServiceResult<DeliveryDto>.Fail("Cần cung cấp NguoiGiaoHangId hoặc NguoiDungId của Shipper.", 400);
        }

        var delivery = await _deliveryRepository.GetByIdWithDetailsAsync(giaoHangId, cancellationToken);
        if (delivery is null)
        {
            return ServiceResult<DeliveryDto>.Fail("Không tìm thấy lượt giao hàng.", 404);
        }

        if (delivery.DonHang.TrangThaiDonHang is OrderStatuses.Cancelled or OrderStatuses.Completed)
        {
            return ServiceResult<DeliveryDto>.Fail(
                "Không thể phân công shipper cho đơn hàng đã hủy hoặc đã hoàn thành.",
                400);
        }

        var shipperResult = await ResolveValidShipperAsync(request, cancellationToken);
        if (!shipperResult.Success || shipperResult.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(shipperResult.Message, shipperResult.StatusCode);
        }

        var shipper = shipperResult.Data;
        var now = DateTime.UtcNow;

        if (delivery.TrangThaiGiaoHang == DeliveryStatuses.Pending)
        {
            var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

            delivery.NguoiGiaoHangId = shipper.NguoiGiaoHangId;
            delivery.NguoiGiaoHang = shipper;
            delivery.ThoiGianPhanCong = now;
            delivery.TrangThaiGiaoHang = DeliveryStatuses.Assigned;

            await _deliveryRepository.UpdateDeliveryAsync(delivery, cancellationToken);

            await _notificationService.EnqueueNotificationAsync(
                shipper.NguoiDungId,
                $"Phân công giao đơn hàng #{delivery.DonHangId}",
                $"Bạn vừa được phân công lượt giao hàng #{delivery.GiaoHangId} cho đơn hàng #{delivery.DonHangId}.",
                "DELIVERY_ASSIGNED",
                cancellationToken);

            await _auditLogService.LogDataChangeAsync(
                _currentUserService.UserId,
                "PHAN_CONG_SHIPPER",
                "GiaoHang",
                delivery.GiaoHangId.ToString(),
                $"Admin phân công Shipper #{shipper.NguoiGiaoHangId} cho đơn hàng #{delivery.DonHangId}.",
                oldSnapshot,
                delivery,
                null,
                cancellationToken);

            return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Phân công shipper thành công.");
        }

        if (delivery.TrangThaiGiaoHang is DeliveryStatuses.Rejected or DeliveryStatuses.Failed)
        {
            if (await _deliveryRepository.HasActiveDeliveryForOrderAsync(delivery.DonHangId, cancellationToken))
            {
                return ServiceResult<DeliveryDto>.Fail(
                    "Đơn hàng hiện đã có một lượt giao hàng khác đang hoạt động.",
                    409);
            }

            var newDelivery = new GiaoHang
            {
                DonHangId = delivery.DonHangId,
                NguoiGiaoHangId = shipper.NguoiGiaoHangId,
                TrangThaiGiaoHang = DeliveryStatuses.Assigned,
                ThoiGianPhanCong = now
            };

            var created = await _deliveryRepository.CreateReassignedDeliveryAsync(newDelivery, cancellationToken);
            created.DonHang = delivery.DonHang;
            created.NguoiGiaoHang = shipper;

            await _notificationService.EnqueueNotificationAsync(
                shipper.NguoiDungId,
                $"Phân công giao đơn hàng #{created.DonHangId}",
                $"Bạn vừa được phân công lại lượt giao hàng #{created.GiaoHangId} cho đơn hàng #{created.DonHangId}.",
                "DELIVERY_ASSIGNED",
                cancellationToken);

            await _auditLogService.LogDataChangeAsync(
                _currentUserService.UserId,
                "PHAN_CONG_LAI_SHIPPER",
                "GiaoHang",
                created.GiaoHangId.ToString(),
                $"Admin phân công lại Shipper #{shipper.NguoiGiaoHangId} cho đơn hàng #{created.DonHangId} (thay lượt #{delivery.GiaoHangId}).",
                delivery,
                created,
                null,
                cancellationToken);

            return ServiceResult<DeliveryDto>.Ok(MapToDto(created), "Phân công lại shipper mới thành công.", 201);
        }

        return ServiceResult<DeliveryDto>.Fail(
            $"Không thể phân công lại lượt giao hàng đang ở trạng thái '{delivery.TrangThaiGiaoHang}'.",
            400);
    }

    public async Task<ServiceResult<DeliveryDto>> AcceptDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
        {
            return ServiceResult<DeliveryDto>.Fail("Đơn hàng đã bị hủy, không thể nhận giao.", 400);
        }

        if (delivery.TrangThaiGiaoHang != DeliveryStatuses.Assigned)
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể chấp nhận lượt giao hàng ở trạng thái Assigned (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        delivery.TrangThaiGiaoHang = DeliveryStatuses.Accepted;
        delivery.ThoiGianChapNhan = DateTime.UtcNow;

        await _deliveryRepository.UpdateDeliveryAsync(delivery, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "CHAP_NHAN_GIAO_HANG", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Shipper chấp nhận lượt giao hàng #{delivery.GiaoHangId}.", oldSnapshot, delivery, null, cancellationToken);

        await _notificationService.EnqueueNotificationAsync(
            delivery.DonHang.NguoiDungId,
            $"Shipper đã nhận đơn #{delivery.DonHangId}",
            $"Shipper đã chấp nhận giao đơn hàng #{delivery.DonHangId} của bạn.",
            "DELIVERY_ACCEPTED",
            cancellationToken);

        if (delivery.DonHang.NhaHang is not null)
        {
            await _notificationService.EnqueueNotificationAsync(
                delivery.DonHang.NhaHang.NguoiDungId,
                $"Shipper đã nhận đơn #{delivery.DonHangId}",
                $"Shipper đã chấp nhận lượt giao hàng #{delivery.GiaoHangId} cho đơn hàng #{delivery.DonHangId}.",
                "DELIVERY_ACCEPTED",
                cancellationToken);
        }

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Shipper đã chấp nhận đơn giao hàng.");
    }

    public async Task<ServiceResult<DeliveryDto>> RejectDeliveryAsync(
        int giaoHangId,
        RejectDeliveryRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.LyDoTuChoi))
        {
            return ServiceResult<DeliveryDto>.Fail("Lý do từ chối không được để trống.", 400);
        }

        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.TrangThaiGiaoHang != DeliveryStatuses.Assigned)
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể từ chối lượt giao hàng ở trạng thái Assigned (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        delivery.TrangThaiGiaoHang = DeliveryStatuses.Rejected;
        delivery.LyDoTuChoi = request.LyDoTuChoi.Trim();

        await _deliveryRepository.UpdateDeliveryAsync(delivery, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "TU_CHOI_GIAO_HANG", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Shipper từ chối lượt giao hàng #{delivery.GiaoHangId}.", oldSnapshot, delivery, null, cancellationToken);

        if (delivery.DonHang.NhaHang is not null)
        {
            await _notificationService.EnqueueNotificationAsync(
                delivery.DonHang.NhaHang.NguoiDungId,
                $"Shipper từ chối đơn #{delivery.DonHangId}",
                $"Shipper đã từ chối lượt giao hàng #{delivery.GiaoHangId}. Lý do: {delivery.LyDoTuChoi}.",
                "DELIVERY_REJECTED",
                cancellationToken);
        }

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Shipper đã từ chối lượt giao hàng.");
    }

    public async Task<ServiceResult<DeliveryDto>> PickupDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
        {
            return ServiceResult<DeliveryDto>.Fail("Đơn hàng đã bị hủy, không thể lấy hàng.", 400);
        }

        if (delivery.TrangThaiGiaoHang != DeliveryStatuses.Accepted)
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể lấy hàng khi lượt giao hàng ở trạng thái Accepted (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        delivery.TrangThaiGiaoHang = DeliveryStatuses.PickedUp;
        delivery.ThoiGianLayHang = DateTime.UtcNow;

        await _deliveryRepository.UpdateDeliveryAsync(delivery, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "LAY_HANG", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Shipper xác nhận lấy hàng cho lượt giao #{delivery.GiaoHangId}.", oldSnapshot, delivery, null, cancellationToken);

        await _notificationService.EnqueueNotificationAsync(
            delivery.DonHang.NguoiDungId,
            $"Shipper đã lấy hàng cho đơn #{delivery.DonHangId}",
            $"Shipper đã nhận món ăn tại nhà hàng cho đơn hàng #{delivery.DonHangId}.",
            "DELIVERY_PICKED_UP",
            cancellationToken);

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Shipper đã xác nhận lấy hàng.");
    }

    public async Task<ServiceResult<DeliveryDto>> StartDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
        {
            return ServiceResult<DeliveryDto>.Fail("Đơn hàng đã bị hủy, không thể bắt đầu giao.", 400);
        }

        if (delivery.TrangThaiGiaoHang != DeliveryStatuses.PickedUp)
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể bắt đầu giao khi lượt giao hàng ở trạng thái PickedUp (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        delivery.TrangThaiGiaoHang = DeliveryStatuses.Delivering;
        delivery.DonHang.TrangThaiDonHang = OrderStatuses.Delivering;
        delivery.DonHang.NgayCapNhat = DateTime.UtcNow;

        await _deliveryRepository.UpdateDeliveryAndOrderStatusAsync(delivery, delivery.DonHang, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "BAT_DAU_GIAO_HANG", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Shipper bắt đầu giao hàng cho lượt giao #{delivery.GiaoHangId}.", oldSnapshot, delivery, null, cancellationToken);

        await _notificationService.EnqueueNotificationAsync(
            delivery.DonHang.NguoiDungId,
            $"Đơn hàng #{delivery.DonHangId} đang được giao",
            $"Shipper đang trên đường giao đơn hàng #{delivery.DonHangId} đến bạn.",
            "DELIVERY_STARTED",
            cancellationToken);

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Bắt đầu giao hàng thành công.");
    }

    public async Task<ServiceResult<DeliveryDto>> CompleteDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.DonHang.TrangThaiDonHang == OrderStatuses.Cancelled)
        {
            return ServiceResult<DeliveryDto>.Fail("Đơn hàng đã bị hủy, không thể hoàn thành giao.", 400);
        }

        if (delivery.TrangThaiGiaoHang != DeliveryStatuses.Delivering)
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể hoàn thành khi lượt giao hàng ở trạng thái Delivering (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        var now = DateTime.UtcNow;
        delivery.TrangThaiGiaoHang = DeliveryStatuses.Delivered;
        delivery.ThoiGianGiaoThanhCong = now;
        delivery.DonHang.TrangThaiDonHang = OrderStatuses.Completed;
        delivery.DonHang.NgayCapNhat = now;

        await _deliveryRepository.UpdateDeliveryAndOrderStatusAsync(delivery, delivery.DonHang, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "HOAN_THANH_GIAO_HANG", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Shipper giao thành công lượt giao #{delivery.GiaoHangId}.", oldSnapshot, delivery, null, cancellationToken);

        await _notificationService.EnqueueNotificationAsync(
            delivery.DonHang.NguoiDungId,
            $"Đơn hàng #{delivery.DonHangId} giao thành công",
            $"Đơn hàng #{delivery.DonHangId} của bạn đã được giao thành công.",
            "DELIVERY_COMPLETED",
            cancellationToken);

        if (delivery.DonHang.NhaHang is not null)
        {
            await _notificationService.EnqueueNotificationAsync(
                delivery.DonHang.NhaHang.NguoiDungId,
                $"Đơn hàng #{delivery.DonHangId} đã hoàn thành",
                $"Shipper đã giao thành công đơn hàng #{delivery.DonHangId}.",
                "DELIVERY_COMPLETED",
                cancellationToken);
        }

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Giao hàng thành công.");
    }

    public async Task<ServiceResult<DeliveryDto>> FailDeliveryAsync(
        int giaoHangId,
        FailDeliveryRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.LyDoThatBai))
        {
            return ServiceResult<DeliveryDto>.Fail("Lý do giao hàng thất bại không được để trống.", 400);
        }

        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (delivery.TrangThaiGiaoHang is not (DeliveryStatuses.PickedUp or DeliveryStatuses.Delivering))
        {
            return ServiceResult<DeliveryDto>.Fail(
                $"Chỉ có thể báo giao thất bại khi lượt giao hàng đang ở trạng thái PickedUp hoặc Delivering (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(delivery);

        delivery.TrangThaiGiaoHang = DeliveryStatuses.Failed;
        delivery.LyDoThatBai = request.LyDoThatBai.Trim();

        await _deliveryRepository.UpdateDeliveryAsync(delivery, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            shipperUserId, "GIAO_HANG_THAT_BAI", "GiaoHang", delivery.GiaoHangId.ToString(),
            $"Lượt giao hàng #{delivery.GiaoHangId} thất bại.", oldSnapshot, delivery, null, cancellationToken);

        await _notificationService.EnqueueNotificationAsync(
            delivery.DonHang.NguoiDungId,
            $"Giao đơn hàng #{delivery.DonHangId} thất bại",
            $"Đơn hàng #{delivery.DonHangId} giao không thành công. Lý do: {delivery.LyDoThatBai}.",
            "DELIVERY_FAILED",
            cancellationToken);

        if (delivery.DonHang.NhaHang is not null)
        {
            await _notificationService.EnqueueNotificationAsync(
                delivery.DonHang.NhaHang.NguoiDungId,
                $"Giao đơn hàng #{delivery.DonHangId} thất bại",
                $"Lượt giao hàng #{delivery.GiaoHangId} thất bại. Lý do: {delivery.LyDoThatBai}.",
                "DELIVERY_FAILED",
                cancellationToken);
        }

        return ServiceResult<DeliveryDto>.Ok(MapToDto(delivery), "Đã ghi nhận giao hàng thất bại.");
    }

    public async Task<ServiceResult<DeliveryLocationDto>> AddLocationAsync(
        int giaoHangId,
        AddDeliveryLocationRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.ViDo < -90m || request.ViDo > 90m)
        {
            return ServiceResult<DeliveryLocationDto>.Fail("Vĩ độ phải nằm trong khoảng -90 đến 90.", 400);
        }

        if (request.KinhDo < -180m || request.KinhDo > 180m)
        {
            return ServiceResult<DeliveryLocationDto>.Fail("Kinh độ phải nằm trong khoảng -180 đến 180.", 400);
        }

        if (request.DoChinhXac.HasValue && request.DoChinhXac.Value < 0)
        {
            return ServiceResult<DeliveryLocationDto>.Fail("Độ chính xác GPS không được âm.", 400);
        }

        var check = await LoadAndVerifyAssignedShipperAsync(giaoHangId, shipperUserId, cancellationToken);
        if (!check.Success || check.Data is null)
        {
            return ServiceResult<DeliveryLocationDto>.Fail(check.Message, check.StatusCode);
        }

        var delivery = check.Data;
        if (!DeliveryStatuses.GpsAllowed.Contains(delivery.TrangThaiGiaoHang))
        {
            return ServiceResult<DeliveryLocationDto>.Fail(
                $"Chỉ cho phép cập nhật vị trí GPS khi lượt giao hàng ở trạng thái Accepted, PickedUp hoặc Delivering (hiện tại: {delivery.TrangThaiGiaoHang}).",
                400);
        }

        var location = new LichSuViTriGiaoHang
        {
            GiaoHangId = delivery.GiaoHangId,
            ViDo = request.ViDo,
            KinhDo = request.KinhDo,
            ThoiGianCapNhat = DateTime.UtcNow,
            DoChinhXac = request.DoChinhXac
        };

        await _deliveryRepository.AddLocationAsync(location, cancellationToken);
        return ServiceResult<DeliveryLocationDto>.Ok(MapLocationToDto(location), "Cập nhật vị trí GPS thành công.", 201);
    }

    public async Task<ServiceResult<IReadOnlyList<DeliveryLocationDto>>> GetLocationsAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var delivery = await _deliveryRepository.GetByIdWithDetailsAsync(giaoHangId, cancellationToken);
        if (delivery is null)
        {
            return ServiceResult<IReadOnlyList<DeliveryLocationDto>>.Fail("Không tìm thấy lượt giao hàng.", 404);
        }

        if (!CanViewDelivery(delivery, currentUserId, role))
        {
            return ServiceResult<IReadOnlyList<DeliveryLocationDto>>.Fail(
                "Bạn không có quyền xem lịch sử vị trí của lượt giao hàng này.",
                403);
        }

        var locations = await _deliveryRepository.GetLocationsByDeliveryIdAsync(giaoHangId, cancellationToken);
        return ServiceResult<IReadOnlyList<DeliveryLocationDto>>.Ok(
            locations.Select(MapLocationToDto).ToList(),
            "Lấy lịch sử vị trí giao hàng thành công.");
    }

    public async Task<ServiceResult<DeliveryLocationDto>> GetLatestLocationAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var delivery = await _deliveryRepository.GetByIdWithDetailsAsync(giaoHangId, cancellationToken);
        if (delivery is null)
        {
            return ServiceResult<DeliveryLocationDto>.Fail("Không tìm thấy lượt giao hàng.", 404);
        }

        if (!CanViewDelivery(delivery, currentUserId, role))
        {
            return ServiceResult<DeliveryLocationDto>.Fail(
                "Bạn không có quyền xem vị trí của lượt giao hàng này.",
                403);
        }

        var latest = await _deliveryRepository.GetLatestLocationByDeliveryIdAsync(giaoHangId, cancellationToken);
        if (latest is null)
        {
            return ServiceResult<DeliveryLocationDto>.Fail("Chưa có dữ liệu vị trí GPS cho lượt giao hàng này.", 404);
        }

        return ServiceResult<DeliveryLocationDto>.Ok(
            MapLocationToDto(latest),
            "Lấy vị trí mới nhất thành công.");
    }

    private async Task<ServiceResult<NguoiGiaoHang>> ResolveValidShipperAsync(
        AssignShipperRequest request,
        CancellationToken cancellationToken)
    {
        NguoiGiaoHang? shipper = null;

        if (request.NguoiGiaoHangId.HasValue)
        {
            shipper = await _deliveryRepository.GetShipperByIdWithUserAsync(request.NguoiGiaoHangId.Value, cancellationToken);
            if (shipper is null)
            {
                return ServiceResult<NguoiGiaoHang>.Fail("Không tìm thấy hồ sơ người giao hàng.", 404);
            }
        }
        else if (request.NguoiDungId.HasValue)
        {
            var user = await _userRepository.GetByIdAsync(request.NguoiDungId.Value, cancellationToken);
            if (user is null)
            {
                return ServiceResult<NguoiGiaoHang>.Fail("Không tìm thấy tài khoản người dùng.", 404);
            }

            if (!string.Equals(user.VaiTro, AppRoles.Shipper, StringComparison.Ordinal))
            {
                return ServiceResult<NguoiGiaoHang>.Fail("Tài khoản được chọn không có vai trò Shipper.", 400);
            }

            if (!user.TrangThai)
            {
                return ServiceResult<NguoiGiaoHang>.Fail("Tài khoản Shipper đang bị khóa.", 400);
            }

            shipper = await _deliveryRepository.GetShipperByUserIdWithUserAsync(user.NguoiDungId, cancellationToken);
            if (shipper is null)
            {
                return ServiceResult<NguoiGiaoHang>.Fail("Tài khoản Shipper chưa có hồ sơ người giao hàng.", 404);
            }
        }

        if (shipper is null || shipper.NguoiDung is null)
        {
            return ServiceResult<NguoiGiaoHang>.Fail("Không tìm thấy thông tin shipper hợp lệ.", 404);
        }

        if (!string.Equals(shipper.NguoiDung.VaiTro, AppRoles.Shipper, StringComparison.Ordinal))
        {
            return ServiceResult<NguoiGiaoHang>.Fail("Tài khoản được chọn không có vai trò Shipper.", 400);
        }

        if (!shipper.NguoiDung.TrangThai || !shipper.TrangThaiHoatDong)
        {
            return ServiceResult<NguoiGiaoHang>.Fail("Shipper hiện đang bị khóa hoặc ngừng hoạt động.", 400);
        }

        return ServiceResult<NguoiGiaoHang>.Ok(shipper);
    }

    private async Task<ServiceResult<GiaoHang>> LoadAndVerifyAssignedShipperAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken)
    {
        var delivery = await _deliveryRepository.GetByIdWithDetailsAsync(giaoHangId, cancellationToken);
        if (delivery is null)
        {
            return ServiceResult<GiaoHang>.Fail("Không tìm thấy lượt giao hàng.", 404);
        }

        if (delivery.NguoiGiaoHang is null || delivery.NguoiGiaoHang.NguoiDungId != shipperUserId)
        {
            return ServiceResult<GiaoHang>.Fail("Bạn không có quyền thao tác lượt giao hàng không thuộc về mình.", 403);
        }

        return ServiceResult<GiaoHang>.Ok(delivery);
    }

    private static bool CanViewDelivery(GiaoHang delivery, int currentUserId, string? role)
    {
        if (string.Equals(role, AppRoles.Admin, StringComparison.Ordinal))
        {
            return true;
        }

        if (string.Equals(role, AppRoles.Shipper, StringComparison.Ordinal))
        {
            return delivery.NguoiGiaoHang is not null && delivery.NguoiGiaoHang.NguoiDungId == currentUserId;
        }

        if (string.Equals(role, AppRoles.Customer, StringComparison.Ordinal))
        {
            return delivery.DonHang is not null && delivery.DonHang.NguoiDungId == currentUserId;
        }

        if (string.Equals(role, AppRoles.Restaurant, StringComparison.Ordinal))
        {
            return delivery.DonHang?.NhaHang is not null && delivery.DonHang.NhaHang.NguoiDungId == currentUserId;
        }

        return false;
    }

    private static (bool Invalid, string? Value) NormalizeFilterStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return (false, null);
        }

        var match = DeliveryStatuses.All.FirstOrDefault(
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

    private static DeliveryDto MapToDto(GiaoHang entity) => new()
    {
        GiaoHangId = entity.GiaoHangId,
        DonHangId = entity.DonHangId,
        NguoiGiaoHangId = entity.NguoiGiaoHangId,
        TenNguoiGiaoHang = entity.NguoiGiaoHang?.NguoiDung?.HoTen,
        BienSoXe = entity.NguoiGiaoHang?.BienSoXe,
        TrangThaiGiaoHang = entity.TrangThaiGiaoHang,
        TrangThaiDonHang = entity.DonHang?.TrangThaiDonHang ?? string.Empty,
        DiaChiGiaoHang = entity.DonHang?.DiaChiGiaoHang,
        TenNguoiNhan = entity.DonHang?.TenNguoiNhan,
        SoDienThoaiNhan = entity.DonHang?.SoDienThoaiNhan,
        LyDoTuChoi = entity.LyDoTuChoi,
        LyDoThatBai = entity.LyDoThatBai,
        ThoiGianPhanCong = entity.ThoiGianPhanCong,
        ThoiGianChapNhan = entity.ThoiGianChapNhan,
        ThoiGianLayHang = entity.ThoiGianLayHang,
        ThoiGianGiaoThanhCong = entity.ThoiGianGiaoThanhCong
    };

    private static DeliveryLocationDto MapLocationToDto(LichSuViTriGiaoHang entity) => new()
    {
        LichSuViTriGiaoHangId = entity.LichSuViTriGiaoHangId,
        GiaoHangId = entity.GiaoHangId,
        ViDo = entity.ViDo,
        KinhDo = entity.KinhDo,
        ThoiGianCapNhat = entity.ThoiGianCapNhat,
        DoChinhXac = entity.DoChinhXac
    };
}
