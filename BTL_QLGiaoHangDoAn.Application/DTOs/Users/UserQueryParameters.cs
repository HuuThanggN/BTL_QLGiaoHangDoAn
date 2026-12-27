namespace BTL_QLGiaoHangDoAn.Application.DTOs.Users;

public class UserQueryParameters
{
    public string? Keyword { get; set; }
    public string? Role { get; set; }
    public bool? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
