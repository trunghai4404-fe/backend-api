public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        // Trả về lỗi 400 nếu là lỗi nghiệp vụ (InvalidOperation/BusinessException), ngược lại là 500
        context.Response.StatusCode = (exception is InvalidOperationException || exception is Backend.Domain.Exceptions.BusinessException)
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status500InternalServerError;

        var errorCode = "INTERNAL_SERVER_ERROR";
        if (exception is Backend.Domain.Exceptions.BusinessException bizEx)
        {
            errorCode = bizEx.ErrorCode;
        }
        else if (exception is InvalidOperationException)
        {
            errorCode = "BUSINESS_ERROR";
        }

        var response = Backend.Application.DTOs.Common.ApiResponse.Fail(exception.Message, errorCode);

        return context.Response.WriteAsJsonAsync(response);
    }
}