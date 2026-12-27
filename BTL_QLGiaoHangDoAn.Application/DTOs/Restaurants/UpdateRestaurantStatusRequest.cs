using System.ComponentModel.DataAnnotations;

namespace BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;

public class UpdateRestaurantStatusRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public bool? TrangThai { get; set; }
}
