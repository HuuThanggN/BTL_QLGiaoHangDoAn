using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Shippers;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IShipperService
{
    Task<ServiceResult<PagedResult<ShipperDto>>> GetShippersAsync(
        ShipperQueryParameters query,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> SoftDeleteShipperAsync(
        int id,
        int adminUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ShipperDto>> RestoreShipperAsync(
        int id,
        int adminUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
