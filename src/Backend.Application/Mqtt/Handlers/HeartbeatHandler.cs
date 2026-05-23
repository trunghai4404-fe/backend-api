using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Entities;

namespace Backend.Application.Mqtt.Handlers;

public class HeartbeatHandler : IHeartbeatHandler
{
    private readonly IChargerRepository _chargers;
    private readonly IChargerHeartbeatRepository _hb;
    private readonly IChargingSessionRepository _sessions;
    private readonly IBookingRepository _bookings;
    private readonly RawSignalSamplingService _sampling;

    public HeartbeatHandler(
        IChargerRepository chargers, 
        IChargerHeartbeatRepository hb,
        IChargingSessionRepository sessions,
        IBookingRepository bookings,
        RawSignalSamplingService sampling)
    {
        _chargers = chargers;
        _hb = hb;
        _sessions = sessions;
        _bookings = bookings;
        _sampling = sampling;
    }

    public async Task HandleAsync(string chargerCode, HeartbeatMsg msg, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct);
        if (charger == null) return;

        var ts = (msg.Ts ?? DateTimeOffset.UtcNow).UtcDateTime;
        charger.LastSeenAt = ts;

        if (!string.IsNullOrEmpty(msg.Status))
        {
            if (msg.Status.Equals("OFFLINE", StringComparison.OrdinalIgnoreCase))
            {
                charger.Status = Backend.Domain.Enums.ChargerStatus.OFFLINE;
            }
            else if (msg.Status.Equals("ONLINE", StringComparison.OrdinalIgnoreCase))
            {
                if (charger.Status == Backend.Domain.Enums.ChargerStatus.OFFLINE || charger.Status == Backend.Domain.Enums.ChargerStatus.FAULT)
                {
                    // Check if there is an active session
                    var (runningSessions, _) = await _sessions.SearchAsync(null, charger.Id, Backend.Domain.Enums.SessionState.RUNNING, null, null, 1, 1, ct);
                    if (runningSessions.Any())
                    {
                        charger.Status = Backend.Domain.Enums.ChargerStatus.OCCUPIED;
                    }
                    else
                    {
                        var (pausedSessions, _) = await _sessions.SearchAsync(null, charger.Id, Backend.Domain.Enums.SessionState.PAUSED, null, null, 1, 1, ct);
                        if (pausedSessions.Any())
                        {
                            charger.Status = Backend.Domain.Enums.ChargerStatus.OCCUPIED;
                        }
                        else
                        {
                            // Check if there is an active booking
                            var activeBooking = await _bookings.GetActiveBookingForChargerAsync(charger.Id, ct);
                            if (activeBooking != null)
                            {
                                charger.Status = Backend.Domain.Enums.ChargerStatus.RESERVED;
                            }
                            else
                            {
                                charger.Status = Backend.Domain.Enums.ChargerStatus.AVAILABLE;
                            }
                        }
                    }
                }
            }
            else if (msg.Status.Equals("FAULT", StringComparison.OrdinalIgnoreCase))
            {
                charger.Status = Backend.Domain.Enums.ChargerStatus.FAULT;
            }
        }

        if (_sampling.ShouldPersistHeartbeat(charger.Id, ts, msg.Status))
        {
            await _hb.AddAsync(new ChargerHeartbeat
            {
                ChargerId = charger.Id,
                Ts = ts,
                DeviceStatus = msg.Status,  // "ONLINE" / "OFFLINE"
                Rssi = msg.Rssi,    // dBm, e.g. -80
            }, ct);
        }

        await _chargers.SaveChangesAsync(ct);
    }
}
