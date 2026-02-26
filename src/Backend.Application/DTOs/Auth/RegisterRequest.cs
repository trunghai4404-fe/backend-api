namespace Backend.Application.DTOs.Auth;

public record RegisterRequest(string? Phone, string? Email, string FullName, string Password);
public record LoginRequest(string PhoneOrEmail, string Password);

public record RequestOtpRequest(string PhoneOrEmail, string Purpose);
public record VerifyOtpRequest(string PhoneOrEmail, string Purpose, string Code);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ForgotPasswordRequestOtp(string PhoneOrEmail);
public record ForgotPasswordConfirm(string PhoneOrEmail, string Code, string NewPassword);

public record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, string UserId, string[] Roles);

