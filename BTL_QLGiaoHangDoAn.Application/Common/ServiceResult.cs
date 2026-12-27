namespace BTL_QLGiaoHangDoAn.Application.Common;

public class ServiceResult<T>
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, string message = "Thành công", int statusCode = 200)
        => new() { Success = true, StatusCode = statusCode, Message = message, Data = data };

    public static ServiceResult<T> Fail(string message, int statusCode = 400)
        => new() { Success = false, StatusCode = statusCode, Message = message };
}

public class ServiceResult
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;

    public static ServiceResult Ok(string message = "Thành công", int statusCode = 200)
        => new() { Success = true, StatusCode = statusCode, Message = message };

    public static ServiceResult Fail(string message, int statusCode = 400)
        => new() { Success = false, StatusCode = statusCode, Message = message };
}
