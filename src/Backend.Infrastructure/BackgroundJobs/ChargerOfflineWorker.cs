using Backend.Application.Interfaces;
using Backend.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.BackgroundJobs;

/// <summary>
/// Background Worker chạy mỗi phút để kiểm tra và cập nhật trạng thái OFFLINE 
/// cho các trạm sạc không gửi heartbeat trong khoảng thời gian nhất định.
/// </summary>
public class ChargerOfflineWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan OfflineThreshold = TimeSpan.FromMinutes(5);

    private readonly IServiceProvider _services;
    private readonly ILogger<ChargerOfflineWorker> _logger;

    public ChargerOfflineWorker(IServiceProvider services, ILogger<ChargerOfflineWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ChargerOfflineWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOfflineChargersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ChargerOfflineWorker.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessOfflineChargersAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var chargerRepo = scope.ServiceProvider.GetRequiredService<IChargerRepository>();

        var offlineChargers = await chargerRepo.GetOfflineChargersAsync(OfflineThreshold, ct);

        if (offlineChargers.Count == 0) return;

        _logger.LogInformation("Found {Count} chargers that have not sent heartbeat recently. Updating status to OFFLINE.", offlineChargers.Count);

        foreach (var charger in offlineChargers)
        {
            try
            {
                _logger.LogInformation("Updating charger {Code} (ID: {ChargerId}) to OFFLINE due to timeout", charger.ChargerCode, charger.Id);
                charger.Status = ChargerStatus.OFFLINE;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update charger {ChargerId} status", charger.Id);
            }
        }
        
        await chargerRepo.SaveChangesAsync(ct);
    }
}
