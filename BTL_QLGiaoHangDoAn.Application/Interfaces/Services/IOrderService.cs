using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Orders;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IOrderService
{
    Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(
        CreateOrderRequest request,
        int customerUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(
        OrderQueryParameters query,
        int customerUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetRestaurantOrdersAsync(
        OrderQueryParameters query,
        int restaurantUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<OrderSummaryDto>>> GetAllOrdersAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailDto>> GetOrderByIdAsync(
        int donHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailDto>> CancelOrderAsync(
        int donHangId,
        int customerUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailDto>> ConfirmOrderAsync(
        int donHangId,
        int restaurantUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailDto>> RejectOrderAsync(
        int donHangId,
        RejectOrderRequest? request,
        int restaurantUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailDto>> UpdateRestaurantOrderStatusAsync(
        int donHangId,
        UpdateOrderStatusRequest request,
        int restaurantUserId,
        CancellationToken cancellationToken = default);
}
