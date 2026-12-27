using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required(ErrorMessage = "RefreshToken không được để trống.")]
    public string RefreshToken { get; set; } = string.Empty;
}
