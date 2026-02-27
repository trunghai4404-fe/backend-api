using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IInvoiceRepository
{
    Task<Invoice?> FindBySessionIdAsync(Guid sessionId, CancellationToken ct);
    Task AddAsync(Invoice invoice, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}