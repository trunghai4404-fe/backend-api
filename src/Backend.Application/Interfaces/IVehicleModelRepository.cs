using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IVehicleModelRepository
{
    Task<IReadOnlyList<VehicleModel>> GetAllActiveAsync(CancellationToken ct);
    Task<IReadOnlyList<VehicleModel>> GetByBrandAsync(string brand, CancellationToken ct);
    Task<VehicleModel?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(VehicleModel model, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
