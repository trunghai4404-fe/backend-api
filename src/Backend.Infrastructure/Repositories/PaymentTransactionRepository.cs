using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class PaymentTransactionRepository : IPaymentTransactionRepository
{
    private readonly AppDbContext _db;

    public PaymentTransactionRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<PaymentTransaction?> FindByIdAsync(Guid id, CancellationToken ct)
    {
        return _db.PaymentTransactions.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<PaymentTransaction?> FindByProviderTxIdAsync(string providerTxId, CancellationToken ct)
    {
        return _db.PaymentTransactions.FirstOrDefaultAsync(x => x.ProviderTransactionId == providerTxId, ct);
    }

    public Task<PaymentTransaction?> FindByInvoiceIdAsync(Guid invoiceId, CancellationToken ct)
    {
        return _db.PaymentTransactions
            .Where(x => x.TargetId == invoiceId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AddAsync(PaymentTransaction transaction, CancellationToken ct)
    {
        await _db.PaymentTransactions.AddAsync(transaction, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
