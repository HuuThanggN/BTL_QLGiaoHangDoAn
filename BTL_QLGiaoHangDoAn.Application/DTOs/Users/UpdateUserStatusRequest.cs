using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Users;

public class UpdateUserStatusRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public bool? TrangThai { get; set; }
}
