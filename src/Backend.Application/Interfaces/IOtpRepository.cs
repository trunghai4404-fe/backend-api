using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IOtpRepository
{
    Task AddAsync(OtpRequest otp, CancellationToken ct);
    Task<OtpRequest?> GetLatestValidAsync(Guid userId, string purpose, DateTimeOffset now, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}