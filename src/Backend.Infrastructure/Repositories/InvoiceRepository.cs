using Backend.Application.Interfaces;
using Backend.Domain.Entities;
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

    public Task<Invoice?> FindBySessionIdAsync(Guid sessionId, CancellationToken ct)
    {
        return _db.Invoices.FirstOrDefaultAsync(x => x.SessionId == sessionId, ct);
    }

    public async Task AddAsync(Invoice invoice, CancellationToken ct)
        => await _db.Invoices.AddAsync(invoice, ct);

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);
}