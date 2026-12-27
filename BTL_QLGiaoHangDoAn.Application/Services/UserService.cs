using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Users;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class UserService : IUserService
{
    private static readonly string[] ValidRoles =
    [
        AppRoles.Admin,
        AppRoles.Restaurant,
        AppRoles.Shipper,
        AppRoles.Customer
    ];

    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;

    public UserService(
        IUserRepository userRepository,
        IPasswordService passwordService,
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
    }

    public async Task<ServiceResult<PagedResult<UserDetailDto>>> GetUsersAsync(
        UserQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        string? normalizedRole = null;
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            normalizedRole = NormalizeValidRole(query.Role);
            if (normalizedRole is null)
            {
                return ServiceResult<PagedResult<UserDetailDto>>.Fail(
                    "Vai trò lọc không hợp lệ. Chỉ chấp nhận: Admin, Restaurant, Shipper, Customer.",
                    400);
            }
        }

        var (items, totalCount) = await _userRepository.GetPagedAsync(
            query.Keyword?.Trim(),
            normalizedRole,
            query.Status,
            page,
            pageSize,
            cancellationToken);

        var result = new PagedResult<UserDetailDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        return ServiceResult<PagedResult<UserDetailDto>>.Ok(result, "Lấy danh sách tài khoản thành công.");
    }

    public async Task<ServiceResult<UserDetailDto>> GetUserByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy tài khoản.", 404);
        }

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Lấy thông tin tài khoản thành công.");
    }

    public async Task<ServiceResult<UserDetailDto>> CreateUserAsync(
        AdminCreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var validRole = NormalizeValidRole(request.VaiTro);
        if (validRole is null)
        {
            return ServiceResult<UserDetailDto>.Fail(
                "Vai trò không hợp lệ. Chỉ chấp nhận: Admin, Restaurant, Shipper, Customer.",
                400);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            return ServiceResult<UserDetailDto>.Fail("Email đã được sử dụng.", 409);
        }

        var user = new NguoiDung
        {
            HoTen = request.HoTen.Trim(),
            Email = normalizedEmail,
            MatKhau = _passwordService.HashPassword(request.MatKhau),
            SoDienThoai = TrimOrNull(request.SoDienThoai),
            DiaChi = TrimOrNull(request.DiaChi),
            VaiTro = validRole,
            AnhDaiDien = TrimOrNull(request.AnhDaiDien),
            TrangThai = request.TrangThai,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false
        };

        await _userRepository.AddAsync(user, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "TAO_TAI_KHOAN",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Admin tạo tài khoản {user.Email} với vai trò {user.VaiTro}.",
            null,
            user,
            null,
            cancellationToken);

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Tạo tài khoản thành công.", 201);
    }

    public async Task<ServiceResult<UserDetailDto>> UpdateUserAsync(
        int id,
        AdminUpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var validRole = NormalizeValidRole(request.VaiTro);
        if (validRole is null)
        {
            return ServiceResult<UserDetailDto>.Fail(
                "Vai trò không hợp lệ. Chỉ chấp nhận: Admin, Restaurant, Shipper, Customer.",
                400);
        }

        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy tài khoản.", 404);
        }

        if (user.VaiTro == AppRoles.Admin && user.TrangThai && validRole != AppRoles.Admin)
        {
            var activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                return ServiceResult<UserDetailDto>.Fail(
                    "Không thể thay đổi vai trò của tài khoản Admin cuối cùng đang hoạt động.",
                    400);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(user);

        user.HoTen = request.HoTen.Trim();
        user.SoDienThoai = TrimOrNull(request.SoDienThoai);
        user.DiaChi = TrimOrNull(request.DiaChi);
        user.VaiTro = validRole;
        user.AnhDaiDien = TrimOrNull(request.AnhDaiDien);
        user.NgayCapNhat = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "CAP_NHAT_TAI_KHOAN",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Admin cập nhật thông tin tài khoản {user.Email}.",
            oldSnapshot,
            user,
            null,
            cancellationToken);

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Cập nhật tài khoản thành công.");
    }

    public async Task<ServiceResult<UserDetailDto>> UpdateUserStatusAsync(
        int id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TrangThai is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Trạng thái không được để trống.", 400);
        }

        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy tài khoản.", 404);
        }

        var targetStatus = request.TrangThai.Value;

        if (!targetStatus && user.VaiTro == AppRoles.Admin && user.TrangThai)
        {
            var activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                return ServiceResult<UserDetailDto>.Fail(
                    "Không thể khóa tài khoản Admin cuối cùng đang hoạt động.",
                    400);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(user);

        user.TrangThai = targetStatus;
        user.NgayCapNhat = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);

        if (!targetStatus)
        {
            await _userRepository.RevokeActiveRefreshTokensAsync(user.NguoiDungId, cancellationToken);
        }

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            targetStatus ? "MO_KHOA_TAI_KHOAN" : "KHOA_TAI_KHOAN",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Admin {(targetStatus ? "mở khóa" : "khóa")} tài khoản {user.Email}.",
            oldSnapshot,
            user,
            null,
            cancellationToken);

        var message = targetStatus ? "Mở khóa tài khoản thành công." : "Khóa tài khoản thành công.";
        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), message);
    }

    public async Task<ServiceResult<UserDetailDto>> GetMyProfileAsync(
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(currentUserId, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy hồ sơ người dùng.", 404);
        }

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Lấy hồ sơ cá nhân thành công.");
    }

    public async Task<ServiceResult<UserDetailDto>> UpdateMyProfileAsync(
        int currentUserId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(currentUserId, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy hồ sơ người dùng.", 404);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(user);

        user.HoTen = request.HoTen.Trim();
        user.SoDienThoai = TrimOrNull(request.SoDienThoai);
        user.DiaChi = TrimOrNull(request.DiaChi);
        user.AnhDaiDien = TrimOrNull(request.AnhDaiDien);
        user.NgayCapNhat = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            currentUserId,
            "CAP_NHAT_HO_SO",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Người dùng {user.Email} cập nhật hồ sơ cá nhân.",
            oldSnapshot,
            user,
            null,
            cancellationToken);

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Cập nhật hồ sơ cá nhân thành công.");
    }

    public async Task<ServiceResult> SoftDeleteUserAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return ServiceResult.Fail("Không tìm thấy tài khoản.", 404);
        }

        if (user.VaiTro == AppRoles.Admin && user.TrangThai)
        {
            var activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                return ServiceResult.Fail("Không thể xóa mềm tài khoản Admin cuối cùng đang hoạt động.", 400);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(user);

        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.TrangThai = false;
        user.NgayCapNhat = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _userRepository.RevokeActiveRefreshTokensAsync(user.NguoiDungId, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "XOA_MEM_TAI_KHOAN",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Admin xóa mềm tài khoản {user.Email}.",
            oldSnapshot,
            user,
            null,
            cancellationToken);

        return ServiceResult.Ok("Xóa mềm tài khoản thành công.");
    }

    public async Task<ServiceResult<UserDetailDto>> RestoreUserAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdIncludingDeletedAsync(id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDetailDto>.Fail("Không tìm thấy tài khoản.", 404);
        }

        if (!user.IsDeleted)
        {
            return ServiceResult<UserDetailDto>.Fail("Tài khoản chưa bị xóa mềm.", 400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(user);

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.TrangThai = true;
        user.NgayCapNhat = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);

        await _auditLogService.LogDataChangeAsync(
            _currentUserService.UserId,
            "KHOI_PHUC_TAI_KHOAN",
            "NguoiDung",
            user.NguoiDungId.ToString(),
            $"Admin khôi phục tài khoản {user.Email}.",
            oldSnapshot,
            user,
            null,
            cancellationToken);

        return ServiceResult<UserDetailDto>.Ok(MapToDto(user), "Khôi phục tài khoản thành công.");
    }

    private static string? NormalizeValidRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        var trimmed = role.Trim();
        return ValidRoles.FirstOrDefault(r => string.Equals(r, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static UserDetailDto MapToDto(NguoiDung user) => new()
    {
        NguoiDungId = user.NguoiDungId,
        HoTen = user.HoTen,
        Email = user.Email,
        SoDienThoai = user.SoDienThoai,
        DiaChi = user.DiaChi,
        VaiTro = user.VaiTro,
        AnhDaiDien = user.AnhDaiDien,
        TrangThai = user.TrangThai,
        NgayTao = user.NgayTao,
        NgayCapNhat = user.NgayCapNhat
    };
}
