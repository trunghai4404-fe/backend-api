using Backend.Application.DTOs.Users;
using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Invoice;

public record InvoiceResponse(
    Guid Id,
    Guid SessionId,
    UserMeResponse User,
    decimal OriginalAmount,
    decimal DiscountAmount,
    decimal Amount,
    string Currency,
    InvoiceStatus Status,
    DateTime? PaidAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);