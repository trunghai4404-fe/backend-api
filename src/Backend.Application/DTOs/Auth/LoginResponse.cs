namespace Backend.Application.DTOs.Auth;

public class LoginResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? ErrorCode { get; set; }
    public object? Data { get; set; }

    public static LoginResponse CreateSuccess(AuthResponse data, string message = "Đăng nhập thành công")
    {
        return new LoginResponse { Success = true, Message = message, Data = data };
    }

    public static LoginResponse CreateFailure(string message, string errorCode, object? data = null)
    {
        return new LoginResponse { Success = false, Message = message, ErrorCode = errorCode, Data = data };
    }
}