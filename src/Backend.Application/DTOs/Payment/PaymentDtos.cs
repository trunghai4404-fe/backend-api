namespace Backend.Application.DTOs.Payment;

public record PaymentRequest(
    decimal Amount,
    string Description,
    string IpAddress
);

public record PaymentResponse(
    bool Success,
    string Message,
    string PaymentUrl,
    Guid TransactionId
);

public record VnPayIpnResponse(string RspCode, string Message);
