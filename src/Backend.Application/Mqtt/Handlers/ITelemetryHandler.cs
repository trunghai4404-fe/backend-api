using Backend.Application.DTOs.Mqtt;

namespace Backend.Application.Mqtt.Handlers;

public interface ITelemetryHandler
{
    Task HandleAsync(string chargerCode, TelemetryMsg msg, CancellationToken ct);
}