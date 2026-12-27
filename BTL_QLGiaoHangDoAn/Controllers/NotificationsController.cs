using Asp.Versioning;
using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Notifications;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTL_QLGiaoHangDoAn.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/notifications")]
[Route("api/notifications")]
[Authorize(Policy = AppPolicies.AuthenticatedUser)]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUserService;

    public NotificationsController(
        INotificationService notificationService,
        ICurrentUserService currentUserService)
    {
        _notificationService = notificationService;
        _currentUserService = currentUserService;
    }

    [HttpGet("my-notifications")]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] NotificationQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _notificationService.GetMyNotificationsAsync(
            query, _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _notificationService.GetUnreadCountAsync(
            _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _notificationService.MarkAsReadAsync(
            id, _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _notificationService.MarkAllAsReadAsync(
            _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteNotification(
        int id,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is null) return Unauthorized();

        var result = await _notificationService.DeleteNotificationAsync(
            id, _currentUserService.UserId.Value, cancellationToken);

        return StatusCode(result.StatusCode, result);
    }
}
