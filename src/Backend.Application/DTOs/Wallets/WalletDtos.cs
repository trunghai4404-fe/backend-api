using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Wallets;

public record WalletResponse(
    Guid Id,
    Guid UserId,
    decimal Balance,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record WalletTransactionResponse(
    Guid Id,
    Guid WalletId,
    decimal Amount,
    WalletTxType TxType,
    string? ReferenceId,
    string? Description,
    DateTimeOffset CreatedAt
);

public record TopupRequest(
    decimal Amount,
    string? Description
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);
