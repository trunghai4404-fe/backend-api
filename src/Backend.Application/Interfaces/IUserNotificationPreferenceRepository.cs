using System;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IUserNotificationPreferenceRepository
{
    Task<UserNotificationPreference?> FindByUserIdAsync(Guid userId, CancellationToken ct);
    Task AddAsync(UserNotificationPreference preference, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
