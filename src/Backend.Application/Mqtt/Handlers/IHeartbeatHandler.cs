using Backend.Application.DTOs.Mqtt;

namespace Backend.Application.Mqtt.Handlers;

public interface IHeartbeatHandler
{
    Task HandleAsync(string chargerCode, HeartbeatMsg msg, CancellationToken ct);
}