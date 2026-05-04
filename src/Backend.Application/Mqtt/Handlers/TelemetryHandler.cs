using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;
using Backend.Domain.Enums;
using Backend.Domain.Entities;
using Backend.Application.Services;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Mqtt.Handlers;

public class TelemetryHandler : ITelemetryHandler
{
    private readonly IChargerRepository _chargers;
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargingTelemetryRepository _telemetry;
    private readonly IUnitOfWork _uow;
    private readonly IRealtimeNotifier _notifier;
    private readonly CommandService _commandService;
    private readonly ILogger<TelemetryHandler> _logger;

    public TelemetryHandler(
        IChargerRepository chargers,
        IChargingSessionRepository sessions,
        IChargingTelemetryRepository telemetry,
        IUnitOfWork uow,
        IRealtimeNotifier notifier,
        CommandService commandService,
        ILogger<TelemetryHandler> logger)
    {
        _chargers = chargers;
        _sessions = sessions;
        _telemetry = telemetry;
        _uow = uow;
        _notifier = notifier;
        _commandService = commandService;
        _logger = logger;
    }

    public async Task HandleAsync(string chargerCode, TelemetryMsg msg, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct)
            ?? throw new InvalidOperationException("Charger not found.");

        var session = await _sessions.FindByIdAsync(msg.SessionId, ct)
            ?? throw new InvalidOperationException("Session not found.");

        if (session.ChargerId != charger.Id) return;

        // lưu telemetry
        await _telemetry.AddAsync(new ChargingTelemetry
        {
            ChargerId = charger.Id,
            SessionId = session.Id,
            Ts = (msg.Ts ?? DateTimeOffset.UtcNow).UtcDateTime,
            Voltage = msg.Voltage,
            Current = msg.Current,
            PowerW = msg.PowerW,
            EnergyWhTotal = msg.EnergyWhTotal,
            TemperatureC = msg.TemperatureC,
            PayloadJson = msg.PayloadJson
        }, ct);

        // update lastSeen
        charger.LastSeenAt = DateTime.UtcNow;

        // delta
        decimal deltaWh = 0m;
        if (session.LastEnergyWhTotal.HasValue)
        {
            deltaWh = msg.EnergyWhTotal - session.LastEnergyWhTotal.Value;
            if (deltaWh < 0) deltaWh = 0;
        }
        session.LastEnergyWhTotal = msg.EnergyWhTotal;

        // update state when push button on charger
        if (msg.State == "RUNNING" && session.State == SessionState.PAUSED)
            session.State = SessionState.RUNNING;
        else if (msg.State == "PAUSED" && session.State == SessionState.RUNNING)
            session.State = SessionState.PAUSED;
        else if (msg.State == "STOPPED" && session.State == SessionState.RUNNING)
            session.State = SessionState.STOPPED;

        var deltaKwh = deltaWh / 1000m;
        if (session.State == SessionState.RUNNING || session.State == SessionState.PAUSED)
        {
            session.EnergyKwh += deltaKwh;
            session.Cost += deltaKwh * charger.PricePerKwh;
        }

        await _uow.SaveChangesAsync(ct);

        if (session.State == SessionState.RUNNING && session.TargetAmount.HasValue && session.TargetAmount.Value > 0 && session.Cost >= session.TargetAmount.Value)
        {
            try
            {
                await _commandService.QueueAsync(session.Id, CommandType.STOP, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Không thể gửi lệnh STOP tự động: {Msg}", ex.Message);
            }
        }

        // realtime: group theo session
        await _notifier.NotifyTelemetryAsync(
            session.Id,
            chargerCode,
            session.State.ToString(),
            session.EnergyKwh,
            session.Cost,
            msg.EnergyWhTotal,
            msg.Voltage,
            msg.Current,
            msg.PowerW,
            ct);
    }
}