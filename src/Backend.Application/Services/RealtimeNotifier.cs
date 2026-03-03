using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

public class RealtimeNotifier : IRealtimeNotifier
{
    private readonly ILogger<RealtimeNotifier> _logger;

    public RealtimeNotifier(ILogger<RealtimeNotifier> logger)
    {
        _logger = logger;
    }

    public Task NotifyTelemetryAsync(Guid sessionId, string chargerCode, string sessionState, decimal energyKwh, decimal cost, decimal? lastWhTotal, CancellationToken ct)
    {
        // TODO: Later hook up with SignalR Hub.
        // For now, we just mock the implementation.
        _logger.LogInformation("Realtime: Session {SessionId} on Charger {ChargerCode} -> {State} | {Energy} kWh | {Cost} VND",
            sessionId, chargerCode, sessionState, energyKwh, cost);

        return Task.CompletedTask;
    }
}
