using System.Text.Json.Serialization;

namespace Backend.Application.DTOs.Common;

public class ApiResponse<T>
{
    public bool Success { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null)
    {
        return new ApiResponse<T> { Success = true, Message = message, Data = data };
    }

    public static ApiResponse<T> Fail(string message, string errorCode = "ERROR")
    {
        return new ApiResponse<T> { Success = false, Message = message, ErrorCode = errorCode };
    }
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Ok(string? message = null)
    {
        return new ApiResponse { Success = true, Message = message };
    }

    public static ApiResponse<T> Ok<T>(T data, string? message = null)
    {
        return new ApiResponse<T> { Success = true, Message = message, Data = data };
    }

    public static new ApiResponse Fail(string message, string errorCode = "ERROR")
    {
        return new ApiResponse { Success = false, Message = message, ErrorCode = errorCode };
    }
}
