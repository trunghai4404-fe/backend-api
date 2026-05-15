using System.Text.Json;
using Backend.Application.DTOs.Mqtt;
using Backend.Application.Mqtt.Handlers;

namespace Backend.Application.Mqtt;

public class MqttMessageDispatcher : IMqttMessageDispatcher
{
    private readonly IHeartbeatHandler _heartbeat;
    private readonly ITelemetryHandler _telemetry;
    private readonly IAckHandler _ack;
    private readonly IQrTokenRequestHandler _qrTokenRequest;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MqttMessageDispatcher(
        IHeartbeatHandler heartbeat,
        ITelemetryHandler telemetry,
        IAckHandler ack,
        IQrTokenRequestHandler qrTokenRequest)
    {
        _heartbeat = heartbeat;
        _telemetry = telemetry;
        _ack = ack;
        _qrTokenRequest = qrTokenRequest;
    }

    public async Task DispatchAsync(string topic, string payload, CancellationToken ct)
    {
        // topic: chargers/{chargerCode}/{kind...}
        var chargerCode = ExtractChargerCode(topic);

        if (topic.EndsWith("/heartbeat", StringComparison.OrdinalIgnoreCase))
        {
            var msg = JsonSerializer.Deserialize<HeartbeatMsg>(payload, JsonOpts)
                      ?? new HeartbeatMsg(null, null, null);
            await _heartbeat.HandleAsync(chargerCode, msg, ct);
            return;
        }

        if (topic.EndsWith("/telemetry", StringComparison.OrdinalIgnoreCase))
        {
            var msg = JsonSerializer.Deserialize<TelemetryMsg>(payload, JsonOpts)
                      ?? throw new InvalidOperationException("Telemetry payload invalid.");
            await _telemetry.HandleAsync(chargerCode, msg, ct);
            return;
        }

        if (topic.EndsWith("/commands/ack", StringComparison.OrdinalIgnoreCase))
        {
            var msg = JsonSerializer.Deserialize<AckMsg>(payload, JsonOpts)
                      ?? throw new InvalidOperationException("Ack payload invalid.");
            await _ack.HandleAsync(chargerCode, msg, ct);
            return;
        }

        if (topic.EndsWith("/qr/request", StringComparison.OrdinalIgnoreCase))
        {
            var msg = JsonSerializer.Deserialize<QrTokenRequestMsg>(payload, JsonOpts)
                      ?? new QrTokenRequestMsg(null, null);
            await _qrTokenRequest.HandleAsync(chargerCode, msg, ct);
            return;
        }

        // ignore unknown
    }

    private static string ExtractChargerCode(string topic)
    {
        // chargers/{chargerCode}/...
        var parts = topic.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) throw new InvalidOperationException($"Invalid topic: {topic}");
        return parts[1];
    }
}
