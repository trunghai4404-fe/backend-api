using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;

namespace Backend.Application.Mqtt.Handlers;

public class HeartbeatHandler : IHeartbeatHandler
{
    private readonly IChargerRepository _chargers;
    private readonly IChargerHeartbeatRepository _hb;

    public HeartbeatHandler(IChargerRepository chargers, IChargerHeartbeatRepository hb)
    {
        _chargers = chargers;
        _hb = hb;
    }

    public async Task HandleAsync(string chargerCode, HeartbeatMsg msg, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct);
        if (charger == null) return;

        var ts = (msg.Ts ?? DateTimeOffset.UtcNow).UtcDateTime;
        charger.LastSeenAt = ts;

        await _hb.AddAsync(new ChargerHeartbeat
        {
            ChargerId = charger.Id,
            Ts = ts,
            DeviceStatus = msg.Status,  // "ONLINE" / "OFFLINE"
            Rssi = msg.Rssi,    // dBm, e.g. -80
        }, ct);

        await _chargers.SaveChangesAsync(ct);
    }
}
