using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Deliveries;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IDeliveryService
{
    Task<ServiceResult<PagedResult<DeliveryDto>>> GetAllDeliveriesAsync(
        DeliveryQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<DeliveryDto>>> GetMyDeliveriesAsync(
        DeliveryQueryParameters query,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> GetDeliveryByIdAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> AssignShipperAsync(
        int giaoHangId,
        AssignShipperRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> AcceptDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> RejectDeliveryAsync(
        int giaoHangId,
        RejectDeliveryRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> PickupDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> StartDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> CompleteDeliveryAsync(
        int giaoHangId,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryDto>> FailDeliveryAsync(
        int giaoHangId,
        FailDeliveryRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryLocationDto>> AddLocationAsync(
        int giaoHangId,
        AddDeliveryLocationRequest request,
        int shipperUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<DeliveryLocationDto>>> GetLocationsAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DeliveryLocationDto>> GetLatestLocationAsync(
        int giaoHangId,
        int currentUserId,
        string? role,
        CancellationToken cancellationToken = default);
}
