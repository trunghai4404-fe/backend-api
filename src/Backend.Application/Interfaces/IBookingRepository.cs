using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> FindByIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Gets the current booking on a charger while it is still being held by the user.
    /// Valid states: Pending, Active.
    /// </summary>
    Task<Booking?> GetActiveBookingForChargerAsync(Guid chargerId, CancellationToken ct);

    /// <summary>
    /// Gets the current booking of a user while it is still being held or being used.
    /// Valid states: Pending, Active.
    /// </summary>
    Task<Booking?> GetActiveBookingForUserAsync(Guid userId, CancellationToken ct);

    /// <summary>
    /// Gets the current booking of a user on a specific charger.
    /// Used to apply the booking deposit to the charging invoice.
    /// Valid states: Pending, Active.
    /// </summary>
    Task<Booking?> GetActiveBookingForUserAndChargerAsync(Guid userId, Guid chargerId, CancellationToken ct);

    /// <summary>
    /// Gets the booking that most likely belongs to a finished charging session.
    /// Completed bookings are included because booking status changes after invoice creation.
    /// </summary>
    Task<Booking?> FindRelevantForSessionAsync(
        Guid userId,
        Guid chargerId,
        DateTime? sessionStartAt,
        DateTime? sessionEndAt,
        CancellationToken ct);

    /// <summary>
    /// Gets all expired pending bookings for timeout processing.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(CancellationToken ct);

    /// <summary>
    /// Gets the booking eligible for refund when a charger faults.
    /// Valid states: Pending, Active.
    /// </summary>
    Task<Booking?> GetRefundableBookingForChargerAsync(Guid chargerId, CancellationToken ct);

    Task AddAsync(Booking booking, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
