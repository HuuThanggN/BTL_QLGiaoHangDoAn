using System.Collections;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Common;

public static class DataVersionSnapshotHelper
{
    private static readonly HashSet<string> ForbiddenFieldNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "MatKhau",
        "Password",
        "PasswordHash",
        "Token",
        "AccessToken",
        "RefreshToken",
        "TokenThayThe",
        "SecretKey",
        "Authorization",
        "Salt"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = false
    };

    public static Dictionary<string, object?>? BuildSafeSnapshot(object? source)
    {
        if (source is null) return null;

        return source switch
        {
            NguoiDung u => new Dictionary<string, object?>
            {
                ["nguoiDungId"] = u.NguoiDungId,
                ["hoTen"] = u.HoTen,
                ["email"] = u.Email,
                ["soDienThoai"] = u.SoDienThoai,
                ["diaChi"] = u.DiaChi,
                ["vaiTro"] = u.VaiTro,
                ["anhDaiDien"] = u.AnhDaiDien,
                ["trangThai"] = u.TrangThai,
                ["isDeleted"] = u.IsDeleted,
                ["deletedAt"] = u.DeletedAt
            },
            NhaHang r => new Dictionary<string, object?>
            {
                ["nhaHangId"] = r.NhaHangId,
                ["nguoiDungId"] = r.NguoiDungId,
                ["tenNhaHang"] = r.TenNhaHang,
                ["moTa"] = r.MoTa,
                ["diaChi"] = r.DiaChi,
                ["soDienThoai"] = r.SoDienThoai,
                ["anhDaiDien"] = r.AnhDaiDien,
                ["gioMoCua"] = r.GioMoCua?.ToString("HH:mm:ss"),
                ["gioDongCua"] = r.GioDongCua?.ToString("HH:mm:ss"),
                ["trangThai"] = r.TrangThai,
                ["isDeleted"] = r.IsDeleted,
                ["deletedAt"] = r.DeletedAt
            },
            NguoiGiaoHang s => new Dictionary<string, object?>
            {
                ["nguoiGiaoHangId"] = s.NguoiGiaoHangId,
                ["nguoiDungId"] = s.NguoiDungId,
                ["bienSoXe"] = s.BienSoXe,
                ["loaiPhuongTien"] = s.LoaiPhuongTien,
                ["trangThaiHoatDong"] = s.TrangThaiHoatDong,
                ["isDeleted"] = s.IsDeleted,
                ["deletedAt"] = s.DeletedAt
            },
            ThucDon t => new Dictionary<string, object?>
            {
                ["thucDonId"] = t.ThucDonId,
                ["nhaHangId"] = t.NhaHangId,
                ["tenThucDon"] = t.TenThucDon,
                ["moTa"] = t.MoTa,
                ["trangThai"] = t.TrangThai,
                ["isDeleted"] = t.IsDeleted,
                ["deletedAt"] = t.DeletedAt
            },
            DanhMucMonAn c => new Dictionary<string, object?>
            {
                ["danhMucMonAnId"] = c.DanhMucMonAnId,
                ["nhaHangId"] = c.NhaHangId,
                ["tenDanhMuc"] = c.TenDanhMuc,
                ["moTa"] = c.MoTa,
                ["isDeleted"] = c.IsDeleted,
                ["deletedAt"] = c.DeletedAt
            },
            MonAn f => new Dictionary<string, object?>
            {
                ["monAnId"] = f.MonAnId,
                ["thucDonId"] = f.ThucDonId,
                ["danhMucMonAnId"] = f.DanhMucMonAnId,
                ["tenMonAn"] = f.TenMonAn,
                ["moTa"] = f.MoTa,
                ["donGia"] = f.DonGia,
                ["anhMonAn"] = f.AnhMonAn,
                ["trangThai"] = f.TrangThai,
                ["isDeleted"] = f.IsDeleted,
                ["deletedAt"] = f.DeletedAt
            },
            DonHang o => new Dictionary<string, object?>
            {
                ["donHangId"] = o.DonHangId,
                ["nguoiDungId"] = o.NguoiDungId,
                ["nhaHangId"] = o.NhaHangId,
                ["tongTienMonAn"] = o.TongTienMonAn,
                ["phiGiaoHang"] = o.PhiGiaoHang,
                ["tongTien"] = o.TongTien,
                ["trangThaiDonHang"] = o.TrangThaiDonHang,
                ["diaChiGiaoHang"] = o.DiaChiGiaoHang,
                ["tenNguoiNhan"] = o.TenNguoiNhan,
                ["soDienThoaiNhan"] = o.SoDienThoaiNhan,
                ["ghiChu"] = o.GhiChu
            },
            GiaoHang g => new Dictionary<string, object?>
            {
                ["giaoHangId"] = g.GiaoHangId,
                ["donHangId"] = g.DonHangId,
                ["nguoiGiaoHangId"] = g.NguoiGiaoHangId,
                ["trangThaiGiaoHang"] = g.TrangThaiGiaoHang,
                ["lyDoTuChoi"] = g.LyDoTuChoi,
                ["lyDoThatBai"] = g.LyDoThatBai,
                ["thoiGianPhanCong"] = g.ThoiGianPhanCong,
                ["thoiGianChapNhan"] = g.ThoiGianChapNhan,
                ["thoiGianLayHang"] = g.ThoiGianLayHang,
                ["thoiGianGiaoThanhCong"] = g.ThoiGianGiaoThanhCong
            },
            HoaDon h => new Dictionary<string, object?>
            {
                ["hoaDonId"] = h.HoaDonId,
                ["donHangId"] = h.DonHangId,
                ["phuongThucThanhToan"] = h.PhuongThucThanhToan,
                ["trangThaiThanhToan"] = h.TrangThaiThanhToan,
                ["tongTien"] = h.TongTien,
                ["maGiaoDich"] = h.MaGiaoDich,
                ["ngayThanhToan"] = h.NgayThanhToan,
                ["ngayHoanTien"] = h.NgayHoanTien
            },
            IDictionary<string, object?> dict => SanitizeDictionary(dict),
            _ => SanitizeArbitraryObject(source)
        };
    }

    public static string SerializeVersionPayload(string? summary, object? oldValue, object? newValue)
    {
        var payload = new
        {
            isVersioned = true,
            summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim(),
            oldValue = BuildSafeSnapshot(oldValue),
            newValue = BuildSafeSnapshot(newValue)
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    public static (bool IsVersioned, string? Summary, JsonElement? OldValue, JsonElement? NewValue) ParseVersionPayload(string? moTa)
    {
        if (string.IsNullOrWhiteSpace(moTa))
        {
            return (false, null, null, null);
        }

        var trimmed = moTa.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return (false, moTa, null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (false, moTa, null, null);
            }

            var hasMarker = root.TryGetProperty("isVersioned", out var markerProp) &&
                            markerProp.ValueKind == JsonValueKind.True;
            var hasOld = root.TryGetProperty("oldValue", out var oldProp);
            var hasNew = root.TryGetProperty("newValue", out var newProp);

            if (!hasMarker && !hasOld && !hasNew)
            {
                return (false, moTa, null, null);
            }

            string? summary = null;
            if (root.TryGetProperty("summary", out var summaryProp) && summaryProp.ValueKind == JsonValueKind.String)
            {
                summary = summaryProp.GetString();
            }

            JsonElement? oldEl = hasOld && oldProp.ValueKind != JsonValueKind.Null ? oldProp.Clone() : null;
            JsonElement? newEl = hasNew && newProp.ValueKind != JsonValueKind.Null ? newProp.Clone() : null;

            return (true, summary, oldEl, newEl);
        }
        catch (JsonException)
        {
            return (false, moTa, null, null);
        }
    }

    private static Dictionary<string, object?> SanitizeDictionary(IDictionary<string, object?> dict)
    {
        var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in dict)
        {
            if (IsForbiddenKey(kv.Key)) continue;
            if (kv.Value is null || IsScalar(kv.Value.GetType()))
            {
                result[kv.Key] = kv.Value is TimeOnly t ? t.ToString("HH:mm:ss") : kv.Value;
            }
        }
        return result;
    }

    private static Dictionary<string, object?> SanitizeArbitraryObject(object source)
    {
        var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var props = source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in props)
        {
            if (!prop.CanRead || IsForbiddenKey(prop.Name)) continue;
            if (!IsScalar(prop.PropertyType)) continue; // Bỏ qua navigation properties và collections

            var val = prop.GetValue(source);
            var camelName = char.ToLowerInvariant(prop.Name[0]) + prop.Name[1..];
            result[camelName] = val is TimeOnly t ? t.ToString("HH:mm:ss") : val;
        }
        return result;
    }

    private static bool IsForbiddenKey(string name)
    {
        if (ForbiddenFieldNames.Contains(name)) return true;
        return name.Contains("Password", StringComparison.OrdinalIgnoreCase)
            || name.Contains("MatKhau", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Token", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Secret", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsScalar(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (underlying.IsPrimitive || underlying.IsEnum) return true;
        if (underlying == typeof(string)
            || underlying == typeof(decimal)
            || underlying == typeof(DateTime)
            || underlying == typeof(DateTimeOffset)
            || underlying == typeof(DateOnly)
            || underlying == typeof(TimeOnly)
            || underlying == typeof(TimeSpan)
            || underlying == typeof(Guid))
        {
            return true;
        }

        if (typeof(IEnumerable).IsAssignableFrom(underlying)) return false;
        return false;
    }
}
