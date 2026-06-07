using System;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IUserLocationRepository
{
    Task<UserLocation?> FindByUserIdAsync(Guid userId, CancellationToken ct);
    Task AddAsync(UserLocation location, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
