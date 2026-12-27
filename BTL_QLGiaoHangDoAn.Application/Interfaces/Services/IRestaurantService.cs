using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IRestaurantService
{
    Task<ServiceResult<PagedResult<RestaurantDetailDto>>> GetRestaurantsAsync(
        RestaurantQueryParameters query,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RestaurantDetailDto>> GetRestaurantByIdAsync(
        int id,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RestaurantDetailDto>> GetMyRestaurantAsync(
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RestaurantDetailDto>> CreateRestaurantAsync(
        CreateRestaurantRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RestaurantDetailDto>> UpdateRestaurantAsync(
        int id,
        UpdateRestaurantRequest request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RestaurantDetailDto>> UpdateRestaurantStatusAsync(
        int id,
        UpdateRestaurantStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> SoftDeleteRestaurantAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<RestaurantDetailDto>> RestoreRestaurantAsync(int id, CancellationToken cancellationToken = default);
}
