using Backend.Application.DTOs.Users;

namespace Backend.Application.Interfaces;

public interface IUserLocationService
{
    Task<UpdateUserLocationResponse> UpdateLocationAsync(Guid userId, UpdateUserLocationRequest request, CancellationToken ct);
}
