using Backend.Application.DTOs.Mqtt;

namespace Backend.Application.Mqtt.Handlers;

public interface IAckHandler
{
    Task HandleAsync(string chargerCode, AckMsg msg, CancellationToken ct);
}