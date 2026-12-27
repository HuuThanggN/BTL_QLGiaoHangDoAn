using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[Route("api/auth-test")]
public class AuthorizationTestController : ControllerBase
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IGenericRepository<NhaHang> _nhaHangRepository;
    private readonly IGenericRepository<DonHang> _donHangRepository;
    private readonly IGenericRepository<GiaoHang> _giaoHangRepository;
    private readonly IGenericRepository<NguoiGiaoHang> _nguoiGiaoHangRepository;

    public AuthorizationTestController(
        ICurrentUserService currentUserService,
        IGenericRepository<NhaHang> nhaHangRepository,
        IGenericRepository<DonHang> donHangRepository,
        IGenericRepository<GiaoHang> giaoHangRepository,
        IGenericRepository<NguoiGiaoHang> nguoiGiaoHangRepository)
    {
        _currentUserService = currentUserService;
        _nhaHangRepository = nhaHangRepository;
        _donHangRepository = donHangRepository;
        _giaoHangRepository = giaoHangRepository;
        _nguoiGiaoHangRepository = nguoiGiaoHangRepository;
    }

    [Authorize(Policy = AppPolicies.AdminOnly)]
    [HttpGet("admin")]
    public IActionResult CheckAdminAccess()
        => Ok(new { message = "Truy cập thành công endpoint AdminOnly.", userId = _currentUserService.UserId, role = _currentUserService.Role });

    [Authorize(Policy = AppPolicies.RestaurantOnly)]
    [HttpGet("restaurant")]
    public IActionResult CheckRestaurantAccess()
        => Ok(new { message = "Truy cập thành công endpoint RestaurantOnly.", userId = _currentUserService.UserId, role = _currentUserService.Role });

    [Authorize(Policy = AppPolicies.ShipperOnly)]
    [HttpGet("shipper")]
    public IActionResult CheckShipperAccess()
        => Ok(new { message = "Truy cập thành công endpoint ShipperOnly.", userId = _currentUserService.UserId, role = _currentUserService.Role });

    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [HttpGet("customer")]
    public IActionResult CheckCustomerAccess()
        => Ok(new { message = "Truy cập thành công endpoint CustomerOnly.", userId = _currentUserService.UserId, role = _currentUserService.Role });

    [Authorize(Policy = AppPolicies.RestaurantOrAdmin)]
    [HttpGet("restaurants/{nhaHangId:int}")]
    public async Task<IActionResult> CheckRestaurantOwnership(int nhaHangId, CancellationToken cancellationToken)
    {
        var nhaHang = await _nhaHangRepository.Query()
            .FirstOrDefaultAsync(x => x.NhaHangId == nhaHangId, cancellationToken);

        if (nhaHang is null)
        {
            return NotFound(new { message = "Không tìm thấy nhà hàng." });
        }

        if (!_currentUserService.IsInRole(AppRoles.Admin) && nhaHang.NguoiDungId != _currentUserService.UserId)
        {
            return Forbid();
        }

        return Ok(new
        {
            nhaHang.NhaHangId,
            nhaHang.TenNhaHang,
            nhaHang.NguoiDungId
        });
    }

    [Authorize(Policy = AppPolicies.CustomerOrAdmin)]
    [HttpGet("orders/{donHangId:int}")]
    public async Task<IActionResult> CheckOrderOwnership(int donHangId, CancellationToken cancellationToken)
    {
        var donHang = await _donHangRepository.Query()
            .FirstOrDefaultAsync(x => x.DonHangId == donHangId, cancellationToken);

        if (donHang is null)
        {
            return NotFound(new { message = "Không tìm thấy đơn hàng." });
        }

        if (!_currentUserService.IsInRole(AppRoles.Admin) && donHang.NguoiDungId != _currentUserService.UserId)
        {
            return Forbid();
        }

        return Ok(new
        {
            donHang.DonHangId,
            donHang.NguoiDungId,
            donHang.NhaHangId,
            donHang.TrangThaiDonHang,
            donHang.TongTien
        });
    }

    [Authorize(Policy = AppPolicies.ShipperOrAdmin)]
    [HttpGet("deliveries/{giaoHangId:int}")]
    public async Task<IActionResult> CheckDeliveryOwnership(int giaoHangId, CancellationToken cancellationToken)
    {
        var giaoHang = await _giaoHangRepository.Query()
            .FirstOrDefaultAsync(x => x.GiaoHangId == giaoHangId, cancellationToken);

        if (giaoHang is null)
        {
            return NotFound(new { message = "Không tìm thấy lượt giao hàng." });
        }

        if (!_currentUserService.IsInRole(AppRoles.Admin))
        {
            if (giaoHang.NguoiGiaoHangId is null)
            {
                return Forbid();
            }

            var shipper = await _nguoiGiaoHangRepository.Query()
                .FirstOrDefaultAsync(s => s.NguoiGiaoHangId == giaoHang.NguoiGiaoHangId, cancellationToken);

            if (shipper is null || shipper.NguoiDungId != _currentUserService.UserId)
            {
                return Forbid();
            }
        }

        return Ok(new
        {
            giaoHang.GiaoHangId,
            giaoHang.DonHangId,
            giaoHang.NguoiGiaoHangId,
            giaoHang.TrangThaiGiaoHang
        });
    }
}
