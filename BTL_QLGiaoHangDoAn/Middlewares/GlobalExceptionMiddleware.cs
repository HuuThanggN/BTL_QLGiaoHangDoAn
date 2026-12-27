using System.Text.Json;

namespace BTL_QLGiaoHangDoAn.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client đã hủy request, không ghi lỗi hệ thống.
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            var traceId = context.TraceIdentifier;
            _logger.LogError(
                ex,
                "Lỗi không mong muốn xảy ra. TraceId={TraceId}, Method={Method}, Path={Path}",
                traceId,
                context.Request.Method,
                context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";

            var response = new
            {
                success = false,
                statusCode = StatusCodes.Status500InternalServerError,
                message = _environment.IsDevelopment()
                    ? $"Lỗi hệ thống: {ex.Message}"
                    : "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
                traceId
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}
