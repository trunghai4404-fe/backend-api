using Backend.Application.DTOs.Telemetry;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class TelemetryService
{
    private readonly IUnitOfWork _uow;
    private readonly IChargerRepository _chargers;
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargingTelemetryRepository _telemetry;
    private readonly IChargerCommandRepository _commands;
    private readonly RawSignalSamplingService _sampling;

    public TelemetryService(
        IUnitOfWork uow,
        IChargerRepository chargers,
        IChargingSessionRepository sessions,
        IChargingTelemetryRepository telemetry,
        IChargerCommandRepository commands,
        RawSignalSamplingService sampling)
    {
        _uow = uow;
        _chargers = chargers;
        _sessions = sessions;
        _telemetry = telemetry;
        _commands = commands;
        _sampling = sampling;
    }

    public async Task IngestAsync(string chargerCode, TelemetryIngestRequest req, CancellationToken ct)
    {

        var charger = await _chargers.FindByCodeAsync(chargerCode, ct)
            ?? throw new InvalidOperationException("ChargerCode không tồn tại.");

        var session = await _sessions.FindByIdAsync(req.SessionId, ct)
            ?? throw new InvalidOperationException("Session không tồn tại.");

        if (session.ChargerId != charger.Id)
            throw new InvalidOperationException("Session không thuộc charger này.");

        // chỉ xử lý khi đang RUNNING/PAUSED (tuỳ bạn)
        if (session.State != SessionState.RUNNING && session.State != SessionState.PAUSED)
        {
            // vẫn có thể lưu telemetry để audit nếu muốn
        }

        var isActive = session.State == SessionState.RUNNING || session.State == SessionState.PAUSED;
        if (_sampling.ShouldPersistTelemetry(session.Id, req.Ts, state: null, isActive))
        {
            var t = new ChargingTelemetry
            {
                ChargerId = charger.Id,
                SessionId = session.Id,
                Ts = req.Ts,
                EnergyWhTotal = req.EnergyWhTotal,
                Voltage = req.Voltage,
                Current = req.Current,
                PowerW = req.PowerW,
                TemperatureC = req.TemperatureC,
                PayloadJson = req.PayloadJson
            };

            await _telemetry.AddAsync(t, ct);
        }

        // delta calculation
        decimal deltaWh = 0m;
        if (session.LastEnergyWhTotal.HasValue)
        {
            deltaWh = req.EnergyWhTotal - session.LastEnergyWhTotal.Value;
            if (deltaWh < 0) deltaWh = 0;
        }

        session.LastEnergyWhTotal = req.EnergyWhTotal;

        var deltaKwh = deltaWh / 1000m;
        session.EnergyKwh += deltaKwh;
        session.Cost += deltaKwh * charger.PricePerKwh;
        session.UpdatedAt = DateTime.UtcNow;

        // optional: auto stop when reach target
        if (session.TargetAmount.HasValue && session.Cost >= session.TargetAmount.Value)
        {
            // tạo command STOP QUEUED (không đổi state)
            var cmd = new ChargerCommand
            {
                Id = Guid.NewGuid(),
                ChargerId = charger.Id,
                SessionId = session.Id,
                Type = CommandType.STOP,
                Status = CommandStatus.QUEUED,
                RequestedAt = DateTime.UtcNow
            };
            await _commands.AddAsync(cmd, ct);
        }

        await _uow.SaveChangesAsync(ct);
    }
}
