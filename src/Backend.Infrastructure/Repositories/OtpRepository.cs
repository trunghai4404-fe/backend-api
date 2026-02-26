using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;


namespace Backend.Infrastructure.Repositories;

public class OtpRepository : IOtpRepository
{
    private readonly AppDbContext _db;
    public OtpRepository(AppDbContext db) => _db = db;

    public Task AddAsync(OtpRequest otp, CancellationToken ct) =>
        _db.OtpRequests.AddAsync(otp, ct).AsTask();

    public Task<OtpRequest?> GetLatestValidAsync(Guid userId, string purpose, DateTimeOffset now, CancellationToken ct)
    {
        return _db.OtpRequests
        .Where(x => x.UserId == userId
            && x.Purpose == purpose
            && x.VerifiedAt == null
            && x.ExpiredAt > now)
        .OrderByDescending(x => x.CreatedAt)
        .FirstOrDefaultAsync(ct);
    }



    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}