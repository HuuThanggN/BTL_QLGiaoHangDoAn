namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Services;

public interface IAuditLogService
{
    Task LogAsync(
        int? nguoiDungId,
        string hanhDong,
        string? bangDuLieu,
        string? khoaBanGhi,
        string? moTa,
        string? diaChiIp = null,
        CancellationToken cancellationToken = default);

    Task LogDataChangeAsync(
        int? nguoiDungId,
        string hanhDong,
        string bangDuLieu,
        string khoaBanGhi,
        string? moTaTomTat,
        object? oldValue,
        object? newValue,
        string? diaChiIp = null,
        CancellationToken cancellationToken = default);
}
