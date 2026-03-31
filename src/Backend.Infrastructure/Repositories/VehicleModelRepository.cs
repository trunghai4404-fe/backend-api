using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class VehicleModelRepository : IVehicleModelRepository
{
    private readonly AppDbContext _db;
    public VehicleModelRepository(AppDbContext db) => _db = db;

    public Task<IReadOnlyList<VehicleModel>> GetAllActiveAsync(CancellationToken ct) =>
        _db.VehicleModels
            .Where(v => v.IsActive)
            .OrderBy(v => v.Brand).ThenBy(v => v.ModelName)
            .AsNoTracking()
            .ToListAsync(ct)
            .ContinueWith(t => (IReadOnlyList<VehicleModel>)t.Result, ct);

    public Task<IReadOnlyList<VehicleModel>> GetByBrandAsync(string brand, CancellationToken ct) =>
        _db.VehicleModels
            .Where(v => v.IsActive && EF.Functions.ILike(v.Brand, brand))
            .OrderBy(v => v.ModelName)
            .AsNoTracking()
            .ToListAsync(ct)
            .ContinueWith(t => (IReadOnlyList<VehicleModel>)t.Result, ct);

    public Task<VehicleModel?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.VehicleModels.FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct) =>
        _db.VehicleModels.AnyAsync(v => v.Id == id && v.IsActive, ct);

    public Task AddAsync(VehicleModel model, CancellationToken ct) =>
        _db.VehicleModels.AddAsync(model, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
