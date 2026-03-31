using Backend.Application.Services;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.BackgroundJobs;

/// <summary>
/// Background Worker chạy mỗi 30 giây để kiểm tra và xử lý booking timeout.
/// Kịch bản 2: Người dùng không đến quét QR trong thời gian cho phép.
/// → Tự động hủy booking, không hoàn phí, mở lại trụ.
/// </summary>
public class BookingTimeoutWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceProvider _services;
    private readonly ILogger<BookingTimeoutWorker> _logger;

    public BookingTimeoutWorker(IServiceProvider services, ILogger<BookingTimeoutWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BookingTimeoutWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredBookingsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in BookingTimeoutWorker.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessExpiredBookingsAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var bookingService = scope.ServiceProvider.GetRequiredService<BookingService>();
        var bookingRepo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IBookingRepository>();

        var expiredBookings = await bookingRepo.GetExpiredPendingBookingsAsync(ct);

        if (expiredBookings.Count == 0) return;

        _logger.LogInformation("Found {Count} expired bookings to cancel.", expiredBookings.Count);

        foreach (var booking in expiredBookings)
        {
            try
            {
                _logger.LogInformation("Cancelling expired booking {Code} (charger {ChargerId})",
                    booking.BookingCode, booking.ChargerId);
                await bookingService.HandleExpiredBookingAsync(booking, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cancel booking {BookingId}", booking.Id);
            }
        }
    }
}
