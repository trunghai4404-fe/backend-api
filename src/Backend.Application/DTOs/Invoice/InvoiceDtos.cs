using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Invoice;

public record InvoiceResponse(
    Guid Id,
    Guid SessionId,
    Guid UserId,
    decimal Amount,
    string Currenct,
    InvoiceStatus Status,
    DateTime CreatedAt
);