using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

public class RealtimeNotifier : IRealtimeNotifier
{
    private readonly ILogger<RealtimeNotifier> _logger;
    private readonly IChargingHubContext _hubContext;

    public RealtimeNotifier(ILogger<RealtimeNotifier> logger, IChargingHubContext hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;
    }

    public async Task NotifyTelemetryAsync(Guid sessionId, string chargerCode, string sessionState, decimal energyKwh, decimal cost, decimal? lastWhTotal, CancellationToken ct)
    {
        await _hubContext.SendTelemetryToGroupAsync(sessionId.ToString(), new
        {
            SessionId = sessionId,
            ChargerCode = chargerCode,
            State = sessionState,
            EnergyKwh = energyKwh,
            Cost = cost,
            Timestamp = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("Realtime pushed via interface for Session {SessionId}", sessionId);
    }
}