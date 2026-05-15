using Backend.Application.DTOs.Mqtt;

namespace Backend.Application.Mqtt.Handlers;

public interface IQrTokenRequestHandler
{
    Task HandleAsync(string chargerCode, QrTokenRequestMsg msg, CancellationToken ct);
}
