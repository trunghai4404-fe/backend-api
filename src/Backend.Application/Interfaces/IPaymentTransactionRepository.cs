using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IPaymentTransactionRepository
{
    Task<PaymentTransaction?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<PaymentTransaction?> FindByProviderTxIdAsync(string providerTxId, CancellationToken ct);

    /// <summary>
    /// Finds payment transaction by invoice ID (TargetId).
    /// </summary>
    Task<PaymentTransaction?> FindByInvoiceIdAsync(Guid invoiceId, CancellationToken ct);

    Task AddAsync(PaymentTransaction transaction, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
