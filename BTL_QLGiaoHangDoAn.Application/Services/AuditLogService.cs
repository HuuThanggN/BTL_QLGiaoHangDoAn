using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IAdminReportRepository _repository;

    public AuditLogService(IAdminReportRepository repository)
    {
        _repository = repository;
    }

    public async Task LogAsync(
        int? nguoiDungId,
        string hanhDong,
        string? bangDuLieu,
        string? khoaBanGhi,
        string? moTa,
        string? diaChiIp = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(hanhDong))
        {
            return;
        }

        try
        {
            var entry = new NhatKyHeThong
            {
                NguoiDungId = nguoiDungId,
                HanhDong = Truncate(hanhDong.Trim(), 100),
                BangDuLieu = TruncateOrNull(bangDuLieu, 100),
                KhoaBanGhi = TruncateOrNull(khoaBanGhi, 100),
                MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
                DiaChiIP = TruncateOrNull(diaChiIp, 45),
                ThoiGian = DateTime.UtcNow
            };

            await _repository.AddAuditLogAsync(entry, cancellationToken);
        }
        catch
        {
            // Không để lỗi ghi nhật ký phụ làm hỏng luồng nghiệp vụ chính.
        }
    }

    public async Task LogDataChangeAsync(
        int? nguoiDungId,
        string hanhDong,
        string bangDuLieu,
        string khoaBanGhi,
        string? moTaTomTat,
        object? oldValue,
        object? newValue,
        string? diaChiIp = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(hanhDong) || string.IsNullOrWhiteSpace(bangDuLieu))
        {
            return;
        }

        try
        {
            var serialized = DataVersionSnapshotHelper.SerializeVersionPayload(moTaTomTat, oldValue, newValue);

            var entry = new NhatKyHeThong
            {
                NguoiDungId = nguoiDungId,
                HanhDong = Truncate(hanhDong.Trim(), 100),
                BangDuLieu = Truncate(bangDuLieu.Trim(), 100),
                KhoaBanGhi = TruncateOrNull(khoaBanGhi, 100),
                MoTa = serialized,
                DiaChiIP = TruncateOrNull(diaChiIp, 45),
                ThoiGian = DateTime.UtcNow
            };

            await _repository.AddAuditLogAsync(entry, cancellationToken);
        }
        catch
        {
            // Không để lỗi ghi phiên bản dữ liệu làm hỏng luồng nghiệp vụ chính.
        }
    }

    private static string Truncate(string value, int maxLen)
        => value.Length <= maxLen ? value : value[..maxLen];

    private static string? TruncateOrNull(string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLen ? trimmed : trimmed[..maxLen];
    }
}
