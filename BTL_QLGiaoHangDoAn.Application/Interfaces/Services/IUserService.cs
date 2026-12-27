using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Users;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IUserService
{
    Task<ServiceResult<PagedResult<UserDetailDto>>> GetUsersAsync(
        UserQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> GetUserByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> CreateUserAsync(
        AdminCreateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> UpdateUserAsync(
        int id,
        AdminUpdateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> UpdateUserStatusAsync(
        int id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> GetMyProfileAsync(
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserDetailDto>> UpdateMyProfileAsync(
        int currentUserId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> SoftDeleteUserAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<UserDetailDto>> RestoreUserAsync(int id, CancellationToken cancellationToken = default);
}
