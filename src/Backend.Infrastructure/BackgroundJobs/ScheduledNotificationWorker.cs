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
        _logger.LogInformation("ScheduledNotificationWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessScheduledNotificationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ScheduledNotificationWorker.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessScheduledNotificationsAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();
        await notificationService.ProcessScheduledNotificationsAsync(ct);
    }
}
