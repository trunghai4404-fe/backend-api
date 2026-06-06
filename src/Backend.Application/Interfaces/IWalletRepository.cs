using Backend.Application.DTOs.Wallets;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IWalletRepository
{
    Task<Wallet?> FindByUserIdAsync(Guid userId, CancellationToken ct);
    Task<Wallet> GetOrCreateByUserIdAsync(Guid userId, CancellationToken ct);
    Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct);
    Task<WalletTransaction?> FindInvoicePaymentTransactionAsync(Guid userId, Guid invoiceId, CancellationToken ct);
    Task<(IReadOnlyList<WalletTransaction> items, long total)> GetTransactionsAsync(Guid walletId, int page, int pageSize, CancellationToken ct);
    Task<(IReadOnlyList<RichTransactionResponse> items, long total)> GetTransactionsRichAsync(Guid walletId, int page, int pageSize, CancellationToken ct);
    Task<WalletTransactionDetailResponse?> GetTransactionDetailAsync(Guid walletId, Guid txId, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
