using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IMenuService
{
    // Menus
    Task<ServiceResult<PagedResult<MenuDto>>> GetMenusAsync(
        MenuQueryParameters query, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<PagedResult<MenuDto>>> GetMyMenusAsync(
        MenuQueryParameters query, int currentUserId, CancellationToken cancellationToken = default);
    Task<ServiceResult<MenuDto>> CreateMenuAsync(
        CreateMenuRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<MenuDto>> UpdateMenuAsync(
        int id, UpdateMenuRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteMenuAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<MenuDto>> RestoreMenuAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default);

    // Categories
    Task<ServiceResult<PagedResult<CategoryDto>>> GetCategoriesAsync(
        CategoryQueryParameters query, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryDto>> CreateCategoryAsync(
        CreateCategoryRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(
        int id, UpdateCategoryRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteCategoryAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryDto>> RestoreCategoryAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default);

    // Foods
    Task<ServiceResult<PagedResult<FoodDto>>> GetFoodsAsync(
        FoodQueryParameters query, int currentUserId, string? role, CancellationToken cancellationToken = default);
    Task<ServiceResult<FoodDto>> GetFoodByIdAsync(
        int id, int currentUserId, string? role, CancellationToken cancellationToken = default);
    Task<ServiceResult<FoodDto>> CreateFoodAsync(
        CreateFoodRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<FoodDto>> UpdateFoodAsync(
        int id, UpdateFoodRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<FoodDto>> UpdateFoodStatusAsync(
        int id, UpdateFoodStatusRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteFoodAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ServiceResult<FoodDto>> RestoreFoodAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default);
}
