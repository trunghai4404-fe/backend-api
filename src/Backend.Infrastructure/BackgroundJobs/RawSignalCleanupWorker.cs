using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.BackgroundJobs;

public class RawSignalCleanupWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);
    private static readonly TimeSpan HeartbeatRetention = TimeSpan.FromDays(30);
    private static readonly TimeSpan TelemetryRetention = TimeSpan.FromDays(90);
    private const int BatchSize = 5_000;
    private const int MaxBatchesPerRun = 20;

    private readonly IServiceProvider _services;
    private readonly ILogger<RawSignalCleanupWorker> _logger;

    public RawSignalCleanupWorker(IServiceProvider services, ILogger<RawSignalCleanupWorker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RawSignalCleanupWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RawSignalCleanupWorker.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        var deletedHeartbeats = await DeleteOldRowsAsync(
            db,
            "charger_heartbeats",
            now.Subtract(HeartbeatRetention),
            ct);

        var deletedTelemetry = await DeleteOldRowsAsync(
            db,
            "charging_telemetry",
            now.Subtract(TelemetryRetention),
            ct);

        if (deletedHeartbeats > 0 || deletedTelemetry > 0)
        {
            _logger.LogInformation(
                "Raw signal cleanup deleted {HeartbeatCount} heartbeat rows and {TelemetryCount} telemetry rows.",
                deletedHeartbeats,
                deletedTelemetry);
        }
    }

    private static async Task<int> DeleteOldRowsAsync(
        AppDbContext db,
        string tableName,
        DateTime cutoff,
        CancellationToken ct)
    {
        var totalDeleted = 0;

        for (var i = 0; i < MaxBatchesPerRun; i++)
        {
            var deleted = tableName switch
            {
                "charger_heartbeats" => await db.Database.ExecuteSqlInterpolatedAsync($"""
                    DELETE FROM charger_heartbeats
                    WHERE id IN (
                        SELECT id
                        FROM charger_heartbeats
                        WHERE ts < {cutoff}
                        ORDER BY ts
                        LIMIT {BatchSize}
                    );
                    """, ct),
                "charging_telemetry" => await db.Database.ExecuteSqlInterpolatedAsync($"""
                    DELETE FROM charging_telemetry
                    WHERE id IN (
                        SELECT id
                        FROM charging_telemetry
                        WHERE ts < {cutoff}
                        ORDER BY ts
                        LIMIT {BatchSize}
                    );
                    """, ct),
                _ => 0
            };

            totalDeleted += deleted;
            if (deleted < BatchSize)
            {
                break;
            }
        }

        return totalDeleted;
    }
}
