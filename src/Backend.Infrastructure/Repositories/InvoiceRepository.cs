using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _db;
    public InvoiceRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Invoice?> FindByIdAsync(Guid id, CancellationToken ct)
    {
        return _db.Invoices.Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Invoice?> FindBySessionIdAsync(Guid sessionId, CancellationToken ct)
    {
        return _db.Invoices.FirstOrDefaultAsync(x => x.SessionId == sessionId, ct);
    }

    public async Task<(IReadOnlyList<Invoice> invoices, long total)> SearchAsync(
        Guid? userId,
        InvoiceStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.Invoices.AsQueryable();

        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (from.HasValue) query = query.Where(x => x.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(x => x.CreatedAt <= to.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<int> CountUnpaidByUserAsync(Guid userId, CancellationToken ct)
    {
        return _db.Invoices.CountAsync(x => x.UserId == userId && x.Status == InvoiceStatus.UNPAID, ct);
    }

    public async Task AddAsync(Invoice invoice, CancellationToken ct)
        => await _db.Invoices.AddAsync(invoice, ct);

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (invoice != null)
        {
            _db.Invoices.Remove(invoice);
            await SaveChangesAsync(ct);
        }
    }

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);
}
