using System.Security.Claims;
using BTL_QLGiaoHangDoAn.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BTL_QLGiaoHangDoAn.Hubs;

[Authorize(Policy = AppPolicies.AuthenticatedUser)]
public class NotificationHub : Hub
{
    public static string GetUserGroup(int nguoiDungId) => $"user-{nguoiDungId}";

    public override async Task OnConnectedAsync()
    {
        var rawUserId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? Context.User?.FindFirstValue("NguoiDungId");

        if (!int.TryParse(rawUserId, out var userId) || userId <= 0)
        {
            Context.Abort();
            return;
        }

        // Tự động gắn kết nối vào group riêng của người dùng từ JWT; không cung cấp hàm cho client tự chọn group.
        await Groups.AddToGroupAsync(Context.ConnectionId, GetUserGroup(userId));
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var rawUserId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? Context.User?.FindFirstValue("NguoiDungId");

        if (int.TryParse(rawUserId, out var userId) && userId > 0)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetUserGroup(userId));
        }

        await base.OnDisconnectedAsync(exception);
    }
}
