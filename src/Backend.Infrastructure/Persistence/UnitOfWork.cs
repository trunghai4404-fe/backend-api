using Backend.Application.Interfaces;
using Backend.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    public UnitOfWork(AppDbContext db) => _db = db;

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);

    public Task BeginTransactionAsync(CancellationToken ct)
        => _db.Database.BeginTransactionAsync(ct);

    public Task CommitTransactionAsync(CancellationToken ct)
        => _db.Database.CommitTransactionAsync(ct);

    public Task RollbackTransactionAsync(CancellationToken ct)
        => _db.Database.RollbackTransactionAsync(ct);
}