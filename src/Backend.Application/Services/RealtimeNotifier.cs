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

    public async Task NotifyTelemetryAsync(Guid sessionId, string chargerCode, string sessionState, decimal energyKwh, decimal cost, decimal? lastWhTotal, decimal? voltage, decimal? current, decimal? powerW, CancellationToken ct)
    {
        var payload = new
        {
            SessionId = sessionId,
            ChargerCode = chargerCode,
            State = sessionState,
            EnergyKwh = energyKwh,
            EnergyWhTotal = lastWhTotal,
            Voltage = voltage,
            Current = current,
            PowerW = powerW,
            Cost = cost,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.SendTelemetryToGroupAsync(sessionId.ToString(), payload, ct);

        _logger.LogInformation(
            "Realtime pushed: Session={SessionId}, State={State}, Energy={EnergyKwh}kWh, Cost={Cost}",
            sessionId, sessionState, energyKwh, cost);
    }
}