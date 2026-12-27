namespace BTL_QLGiaoHangDoAn.Application.DTOs.Restaurants;

public class RestaurantQueryParameters
{
    public string? Keyword { get; set; }
    public bool? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
