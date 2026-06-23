using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IVehicleModelRepository
{
    Task<IReadOnlyList<VehicleModel>> GetAllAsync(bool includeInactive, CancellationToken ct);
    Task<IReadOnlyList<VehicleModel>> GetByBrandAsync(string brand, bool includeInactive, CancellationToken ct);
    Task<VehicleModel?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct);
    Task<VehicleModel?> GetByBrandAndModelNameAsync(string brand, string modelName, CancellationToken ct);
    Task AddAsync(VehicleModel model, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
