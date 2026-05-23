using Backend.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.BackgroundJobs;

public class ScheduledNotificationWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceProvider _services;
    private readonly ILogger<ScheduledNotificationWorker> _logger;

    public ScheduledNotificationWorker(IServiceProvider services, ILogger<ScheduledNotificationWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ScheduledNotificationWorker started with interval: {Interval}", Interval);

        using var timer = new PeriodicTimer(Interval);

        // Perform initial scan immediately on startup
        try
        {
            _logger.LogInformation("ScheduledNotificationWorker: Initial scan starting.");
            int count = await ProcessScheduledNotificationsAsync(stoppingToken);
            if (count > 0)
            {
                _logger.LogInformation("ScheduledNotificationWorker: Initial scan processed {Count} notifications.", count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ScheduledNotificationWorker initial scan.");
        }

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                _logger.LogDebug("ScheduledNotificationWorker: Scanning for scheduled notifications.");
                int count = await ProcessScheduledNotificationsAsync(stoppingToken);
                if (count > 0)
                {
                    _logger.LogInformation("ScheduledNotificationWorker: Successfully processed {Count} scheduled notifications.", count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ScheduledNotificationWorker.");
            }
        }
    }

    private async Task<int> ProcessScheduledNotificationsAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();
        return await notificationService.ProcessScheduledNotificationsAsync(ct);
    }
}
