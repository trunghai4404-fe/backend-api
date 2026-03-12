using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class WalletRepository : IWalletRepository
{
    private readonly AppDbContext _db;

    public WalletRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Wallet?> FindByUserIdAsync(Guid userId, CancellationToken ct)
    {
        return _db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);
    }

    public async Task<Wallet> GetOrCreateByUserIdAsync(Guid userId, CancellationToken ct)
    {
        var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);
        if (wallet == null)
        {
            wallet = new Wallet { UserId = userId, Balance = 0 };
            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync(ct);
        }
        return wallet;
    }

    public async Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct)
    {
        await _db.WalletTransactions.AddAsync(transaction, ct);
    }

    public async Task<(IReadOnlyList<WalletTransaction> items, long total)> GetTransactionsAsync(Guid walletId, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.WalletTransactions.Where(t => t.WalletId == walletId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
