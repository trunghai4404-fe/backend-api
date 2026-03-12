using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IPaymentTransactionRepository
{
    Task<PaymentTransaction?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<PaymentTransaction?> FindByProviderTxIdAsync(string providerTxId, CancellationToken ct);
    Task AddAsync(PaymentTransaction transaction, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
