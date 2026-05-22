using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IInvoiceRepository
{
    Task<Invoice?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<Invoice?> FindBySessionIdAsync(Guid sessionId, CancellationToken ct);
    Task<(IReadOnlyList<Invoice> invoices, long total)> SearchAsync(
        Guid? userId,
        InvoiceStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<int> CountUnpaidByUserAsync(Guid userId, CancellationToken ct);
    Task AddAsync(Invoice invoice, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
