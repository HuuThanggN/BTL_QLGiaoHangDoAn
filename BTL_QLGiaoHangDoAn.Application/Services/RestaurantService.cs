using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class RestaurantService : IRestaurantService
{
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICacheService _cacheService;

    public RestaurantService(
        IRestaurantRepository restaurantRepository,
        IUserRepository userRepository,
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService,
        ICacheService cacheService)
    {
        _restaurantRepository = restaurantRepository;
        _userRepository = userRepository;
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
        _cacheService = cacheService;
    }

    public async Task<ServiceResult<PagedResult<RestaurantDetailDto>>> GetRestaurantsAsync(
        RestaurantQueryParameters query,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        // Customer chỉ được xem nhà hàng đang hoạt động (TrangThai = true) -> cache kết quả công khai.
        bool? effectiveStatus = isAdmin ? query.Status : true;
        var keyword = query.Keyword?.Trim();
        string? cacheKey = null;

        if (!isAdmin)
        {
            cacheKey = $"{CachePrefixes.ActiveRestaurants}kw={keyword ?? ""}:p={page}:ps={pageSize}";
            var cached = await _cacheService.GetAsync<PagedResult<RestaurantDetailDto>>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return ServiceResult<PagedResult<RestaurantDetailDto>>.Ok(cached, "Lấy danh sách nhà hàng thành công.");
            }
        }

        var (items, totalCount) = await _restaurantRepository.GetPagedAsync(
            keyword,
            effectiveStatus,
            page,
            pageSize,
            cancellationToken);

        var result = new PagedResult<RestaurantDetailDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        if (cacheKey is not null)
        {
            await _cacheService.SetAsync(
                cacheKey,
                result,
                TimeSpan.FromMinutes(5),
                CachePrefixes.ActiveRestaurants,
                cancellationToken);
        }

        return ServiceResult<PagedResult<RestaurantDetailDto>>.Ok(result, "Lấy danh sách nhà hàng thành công.");
    }

    public async Task<ServiceResult<RestaurantDetailDto>> GetRestaurantByIdAsync(
        int id,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var nhaHang = await _restaurantRepository.GetByIdAsync(id, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Không tìm thấy nhà hàng.", 404);
        }

        if (!isAdmin && !nhaHang.TrangThai)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Nhà hàng hiện không hoạt động.", 403);
        }

        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), "Lấy thông tin nhà hàng thành công.");
    }

    public async Task<ServiceResult<RestaurantDetailDto>> GetMyRestaurantAsync(
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var nhaHang = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Tài khoản hiện tại chưa liên kết hồ sơ nhà hàng.", 404);
        }

        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), "Lấy thông tin nhà hàng của bạn thành công.");
    }

    public async Task<ServiceResult<RestaurantDetailDto>> CreateRestaurantAsync(
        CreateRestaurantRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AreOperatingHoursValid(request.GioMoCua, request.GioDongCua))
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Giờ mở cửa phải nhỏ hơn giờ đóng cửa.", 400);
        }

        var owner = await _userRepository.GetByIdAsync(request.NguoiDungId, cancellationToken);
        if (owner is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Không tìm thấy tài khoản người dùng.", 404);
        }

        if (!string.Equals(owner.VaiTro, AppRoles.Restaurant, StringComparison.Ordinal))
        {
            return ServiceResult<RestaurantDetailDto>.Fail(
                "Chỉ tài khoản có vai trò Restaurant mới được liên kết nhà hàng.",
                400);
        }

        if (await _restaurantRepository.OwnerHasRestaurantAsync(request.NguoiDungId, cancellationToken))
        {
            return ServiceResult<RestaurantDetailDto>.Fail(
                "Tài khoản Restaurant này đã liên kết với một nhà hàng khác.",
                409);
        }

        var nhaHang = new NhaHang
        {
            NguoiDungId = request.NguoiDungId,
            TenNhaHang = request.TenNhaHang.Trim(),
            MoTa = TrimOrNull(request.MoTa),
            DiaChi = request.DiaChi.Trim(),
            SoDienThoai = TrimOrNull(request.SoDienThoai),
            AnhDaiDien = TrimOrNull(request.AnhDaiDien),
            GioMoCua = request.GioMoCua,
            GioDongCua = request.GioDongCua,
            TrangThai = request.TrangThai,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false
        };

        await _restaurantRepository.AddAsync(nhaHang, cancellationToken);
        await InvalidateRestaurantCachesAsync(cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "TAO_NHA_HANG",
            "NhaHang",
            nhaHang.NhaHangId.ToString(),
            $"Admin tạo nhà hàng '{nhaHang.TenNhaHang}' cho NguoiDungId={nhaHang.NguoiDungId}.",
            null,
            nhaHang,
            null,
            cancellationToken);

        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), "Tạo nhà hàng thành công.", 201);
    }

    public async Task<ServiceResult<RestaurantDetailDto>> UpdateRestaurantAsync(
        int id,
        UpdateRestaurantRequest request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!AreOperatingHoursValid(request.GioMoCua, request.GioDongCua))
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Giờ mở cửa phải nhỏ hơn giờ đóng cửa.", 400);
        }

        var nhaHang = await _restaurantRepository.GetByIdAsync(id, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Không tìm thấy nhà hàng.", 404);
        }

        if (!isAdmin && nhaHang.NguoiDungId != currentUserId)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Bạn không có quyền chỉnh sửa nhà hàng này.", 403);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(nhaHang);

        nhaHang.TenNhaHang = request.TenNhaHang.Trim();
        nhaHang.MoTa = TrimOrNull(request.MoTa);
        nhaHang.DiaChi = request.DiaChi.Trim();
        nhaHang.SoDienThoai = TrimOrNull(request.SoDienThoai);
        nhaHang.AnhDaiDien = TrimOrNull(request.AnhDaiDien);
        nhaHang.GioMoCua = request.GioMoCua;
        nhaHang.GioDongCua = request.GioDongCua;
        nhaHang.NgayCapNhat = DateTime.UtcNow;

        await _restaurantRepository.UpdateAsync(nhaHang, cancellationToken);
        await InvalidateRestaurantCachesAsync(cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            currentUserId,
            "CAP_NHAT_NHA_HANG",
            "NhaHang",
            nhaHang.NhaHangId.ToString(),
            $"Cập nhật thông tin nhà hàng '{nhaHang.TenNhaHang}'.",
            oldSnapshot,
            nhaHang,
            null,
            cancellationToken);

        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), "Cập nhật thông tin nhà hàng thành công.");
    }

    public async Task<ServiceResult<RestaurantDetailDto>> UpdateRestaurantStatusAsync(
        int id,
        UpdateRestaurantStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TrangThai is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Trạng thái không được để trống.", 400);
        }

        var nhaHang = await _restaurantRepository.GetByIdAsync(id, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Không tìm thấy nhà hàng.", 404);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(nhaHang);

        nhaHang.TrangThai = request.TrangThai.Value;
        nhaHang.NgayCapNhat = DateTime.UtcNow;

        await _restaurantRepository.UpdateAsync(nhaHang, cancellationToken);
        await InvalidateRestaurantCachesAsync(cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            nhaHang.TrangThai ? "MO_NHA_HANG" : "KHOA_NHA_HANG",
            "NhaHang",
            nhaHang.NhaHangId.ToString(),
            $"Admin cập nhật trạng thái nhà hàng '{nhaHang.TenNhaHang}' thành {(nhaHang.TrangThai ? "Hoạt động" : "Tạm khóa")}.",
            oldSnapshot,
            nhaHang,
            null,
            cancellationToken);

        var message = nhaHang.TrangThai ? "Mở hoạt động nhà hàng thành công." : "Khóa nhà hàng thành công.";
        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), message);
    }

    public async Task<ServiceResult> SoftDeleteRestaurantAsync(int id, CancellationToken cancellationToken = default)
    {
        var nhaHang = await _restaurantRepository.GetByIdAsync(id, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult.Fail("Không tìm thấy nhà hàng.", 404);
        }

        if (await _restaurantRepository.HasActiveOrdersAsync(id, cancellationToken))
        {
            return ServiceResult.Fail(
                "Không thể xóa mềm nhà hàng đang có đơn hàng ở trạng thái Pending, Confirmed, Preparing, ReadyForPickup hoặc Delivering.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(nhaHang);

        nhaHang.IsDeleted = true;
        nhaHang.DeletedAt = DateTime.UtcNow;
        nhaHang.TrangThai = false;
        nhaHang.NgayCapNhat = DateTime.UtcNow;

        await _restaurantRepository.UpdateAsync(nhaHang, cancellationToken);
        await InvalidateRestaurantCachesAsync(cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "XOA_MEM_NHA_HANG",
            "NhaHang",
            nhaHang.NhaHangId.ToString(),
            $"Admin xóa mềm nhà hàng '{nhaHang.TenNhaHang}'.",
            oldSnapshot,
            nhaHang,
            null,
            cancellationToken);

        return ServiceResult.Ok("Xóa mềm nhà hàng thành công.");
    }

    public async Task<ServiceResult<RestaurantDetailDto>> RestoreRestaurantAsync(int id, CancellationToken cancellationToken = default)
    {
        var nhaHang = await _restaurantRepository.GetByIdIncludingDeletedAsync(id, cancellationToken);
        if (nhaHang is null)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Không tìm thấy nhà hàng.", 404);
        }

        if (!nhaHang.IsDeleted)
        {
            return ServiceResult<RestaurantDetailDto>.Fail("Nhà hàng chưa bị xóa mềm.", 400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(nhaHang);

        nhaHang.IsDeleted = false;
        nhaHang.DeletedAt = null;
        nhaHang.TrangThai = true;
        nhaHang.NgayCapNhat = DateTime.UtcNow;

        await _restaurantRepository.UpdateAsync(nhaHang, cancellationToken);
        await InvalidateRestaurantCachesAsync(cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "KHOI_PHUC_NHA_HANG",
            "NhaHang",
            nhaHang.NhaHangId.ToString(),
            $"Admin khôi phục nhà hàng '{nhaHang.TenNhaHang}'.",
            oldSnapshot,
            nhaHang,
            null,
            cancellationToken);

        return ServiceResult<RestaurantDetailDto>.Ok(MapToDto(nhaHang), "Khôi phục nhà hàng thành công.");
    }

    private async Task InvalidateRestaurantCachesAsync(CancellationToken cancellationToken)
    {
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.ActiveRestaurants, cancellationToken);
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.PublicFoods, cancellationToken);
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.Dashboard, cancellationToken);
    }

    private static bool AreOperatingHoursValid(TimeOnly? open, TimeOnly? close)
    {
        if (open.HasValue && close.HasValue)
        {
            return open.Value < close.Value;
        }

        return true;
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static RestaurantDetailDto MapToDto(NhaHang entity) => new()
    {
        NhaHangId = entity.NhaHangId,
        NguoiDungId = entity.NguoiDungId,
        TenNhaHang = entity.TenNhaHang,
        MoTa = entity.MoTa,
        DiaChi = entity.DiaChi,
        SoDienThoai = entity.SoDienThoai,
        AnhDaiDien = entity.AnhDaiDien,
        GioMoCua = entity.GioMoCua,
        GioDongCua = entity.GioDongCua,
        TrangThai = entity.TrangThai,
        NgayTao = entity.NgayTao,
        NgayCapNhat = entity.NgayCapNhat
    };
}
