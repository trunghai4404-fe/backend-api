using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;

    public BookingRepository(AppDbContext db) => _db = db;

    public Task<Booking?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Bookings
            .Include(b => b.Charger).ThenInclude(c => c.Station)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<Booking?> GetActiveBookingForChargerAsync(Guid chargerId, CancellationToken ct) =>
        _db.Bookings.FirstOrDefaultAsync(
            b => b.ChargerId == chargerId
              && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Active), ct);

    public Task<Booking?> GetActiveBookingForUserAsync(Guid userId, CancellationToken ct) =>
        _db.Bookings.FirstOrDefaultAsync(
            b => b.UserId == userId
              && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Active), ct);

    public Task<Booking?> GetActiveBookingForUserAndChargerAsync(Guid userId, Guid chargerId, CancellationToken ct) =>
        _db.Bookings.FirstOrDefaultAsync(
            b => b.UserId == userId
              && b.ChargerId == chargerId
              && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Active), ct);

    public async Task<Booking?> FindRelevantForSessionAsync(
        Guid userId,
        Guid chargerId,
        DateTime? sessionStartAt,
        DateTime? sessionEndAt,
        CancellationToken ct)
    {
        var query = _db.Bookings.Where(
            b => b.UserId == userId
              && b.ChargerId == chargerId
              && b.Status != BookingStatus.Cancelled);

        if (sessionStartAt.HasValue)
        {
            var startedAt = sessionStartAt.Value;
            var booking = await query
                .Where(b => b.StartTime <= startedAt && b.ExpiryTime >= startedAt)
                .OrderByDescending(b => b.CreatedAt)
                .FirstOrDefaultAsync(ct);

            if (booking != null)
            {
                return booking;
            }
        }

        if (sessionEndAt.HasValue)
        {
            var endedAt = sessionEndAt.Value;
            query = query.Where(b => b.StartTime <= endedAt);
        }

        return await query
            .OrderByDescending(b => b.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await _db.Bookings
            .Where(b => b.Status == BookingStatus.Pending && b.ExpiryTime < now)
            .ToListAsync(ct);
    }

    public Task<Booking?> GetRefundableBookingForChargerAsync(Guid chargerId, CancellationToken ct) =>
        _db.Bookings.FirstOrDefaultAsync(
            b => b.ChargerId == chargerId
              && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Active), ct);

    public Task AddAsync(Booking booking, CancellationToken ct) =>
        _db.Bookings.AddAsync(booking, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
