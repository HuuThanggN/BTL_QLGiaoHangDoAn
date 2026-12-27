using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Shippers;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class ShipperService : IShipperService
{
    private readonly IShipperRepository _shipperRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly ICacheService _cacheService;

    public ShipperService(
        IShipperRepository shipperRepository,
        IAuditLogService auditLogService,
        ICacheService cacheService)
    {
        _shipperRepository = shipperRepository;
        _auditLogService = auditLogService;
        _cacheService = cacheService;
    }

    public async Task<ServiceResult<PagedResult<ShipperDto>>> GetShippersAsync(
        ShipperQueryParameters query,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult<PagedResult<ShipperDto>>.Fail("Chỉ Admin mới có quyền xem danh sách người giao hàng.", 403);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch { < 1 => 10, > 100 => 100, _ => query.PageSize };

        var (items, totalCount) = await _shipperRepository.GetPagedAsync(
            query.Keyword?.Trim(), query.TrangThaiHoatDong, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<ShipperDto>>.Ok(new PagedResult<ShipperDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách người giao hàng thành công.");
    }

    public async Task<ServiceResult> SoftDeleteShipperAsync(
        int id,
        int adminUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult.Fail("Chỉ Admin mới có quyền xóa mềm người giao hàng.", 403);
        }

        var shipper = await _shipperRepository.GetByIdAsync(id, cancellationToken);
        if (shipper is null)
        {
            return ServiceResult.Fail("Không tìm thấy hồ sơ người giao hàng.", 404);
        }

        if (await _shipperRepository.HasActiveDeliveriesAsync(id, cancellationToken))
        {
            return ServiceResult.Fail(
                "Không thể xóa mềm người giao hàng đang có lượt giao hàng ở trạng thái Assigned, Accepted, PickedUp hoặc Delivering.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(shipper);

        var now = DateTime.UtcNow;
        shipper.IsDeleted = true;
        shipper.DeletedAt = now;
        shipper.TrangThaiHoatDong = false;

        await _shipperRepository.UpdateAsync(shipper, cancellationToken);
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.Dashboard, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            adminUserId,
            "XOA_MEM_SHIPPER",
            "NguoiGiaoHang",
            shipper.NguoiGiaoHangId.ToString(),
            $"Admin xóa mềm người giao hàng #{shipper.NguoiGiaoHangId}.",
            oldSnapshot,
            shipper,
            null,
            cancellationToken);

        return ServiceResult.Ok("Xóa mềm người giao hàng thành công.");
    }

    public async Task<ServiceResult<ShipperDto>> RestoreShipperAsync(
        int id,
        int adminUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult<ShipperDto>.Fail("Chỉ Admin mới có quyền khôi phục người giao hàng.", 403);
        }

        var shipper = await _shipperRepository.GetByIdIncludingDeletedAsync(id, cancellationToken);
        if (shipper is null)
        {
            return ServiceResult<ShipperDto>.Fail("Không tìm thấy hồ sơ người giao hàng.", 404);
        }

        if (!shipper.IsDeleted)
        {
            return ServiceResult<ShipperDto>.Fail("Người giao hàng chưa bị xóa mềm.", 400);
        }

        if (!await _shipperRepository.IsOwnerUserActiveAsync(shipper.NguoiDungId, cancellationToken))
        {
            return ServiceResult<ShipperDto>.Fail(
                "Không thể khôi phục hồ sơ người giao hàng khi tài khoản người dùng liên kết đã bị xóa mềm.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(shipper);

        shipper.IsDeleted = false;
        shipper.DeletedAt = null;
        // Giữ nguyên trạng thái không hoạt động (TrangThaiHoatDong = false) cho đến khi Admin chủ động bật lại.
        shipper.TrangThaiHoatDong = false;

        await _shipperRepository.UpdateAsync(shipper, cancellationToken);
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.Dashboard, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            adminUserId,
            "KHOI_PHUC_SHIPPER",
            "NguoiGiaoHang",
            shipper.NguoiGiaoHangId.ToString(),
            $"Admin khôi phục người giao hàng #{shipper.NguoiGiaoHangId}.",
            oldSnapshot,
            shipper,
            null,
            cancellationToken);

        return ServiceResult<ShipperDto>.Ok(MapToDto(shipper), "Khôi phục người giao hàng thành công.");
    }

    private static ShipperDto MapToDto(NguoiGiaoHang entity) => new()
    {
        NguoiGiaoHangId = entity.NguoiGiaoHangId,
        NguoiDungId = entity.NguoiDungId,
        HoTen = entity.NguoiDung?.HoTen ?? string.Empty,
        Email = entity.NguoiDung?.Email ?? string.Empty,
        SoDienThoai = entity.NguoiDung?.SoDienThoai,
        BienSoXe = entity.BienSoXe,
        LoaiPhuongTien = entity.LoaiPhuongTien,
        TrangThaiHoatDong = entity.TrangThaiHoatDong,
        TrangThaiTaiKhoan = entity.NguoiDung?.TrangThai ?? false,
        NgayTao = entity.NgayTao
    };
}
