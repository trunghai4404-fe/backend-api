using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;

namespace Backend.Application.Mqtt.Handlers;

public class HeartbeatHandler : IHeartbeatHandler
{
    private readonly IChargerRepository _chargers;

    public HeartbeatHandler(IChargerRepository chargers)
    {
        _chargers = chargers;
    }

    public async Task HandleAsync(string chargerCode, HeartbeatMsg msg, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct);
        if (charger == null) return;

        charger.LastSeenAt = (msg.Ts ?? DateTimeOffset.UtcNow).UtcDateTime;
        await _chargers.SaveChangesAsync(ct);
    }
}
