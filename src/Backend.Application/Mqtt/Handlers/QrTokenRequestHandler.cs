using System.Text.Json;
using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;
using Backend.Application.Services;

namespace Backend.Application.Mqtt.Handlers;

public class QrTokenRequestHandler : IQrTokenRequestHandler
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IChargerRepository _chargers;
    private readonly IMqttPublisher _mqttPublisher;
    private readonly ChargerQrTokenService _qrTokenService;

    public QrTokenRequestHandler(
        IChargerRepository chargers,
        IMqttPublisher mqttPublisher,
        ChargerQrTokenService qrTokenService)
    {
        _chargers = chargers;
        _mqttPublisher = mqttPublisher;
        _qrTokenService = qrTokenService;
    }

    public async Task HandleAsync(string chargerCode, QrTokenRequestMsg msg, CancellationToken ct)
    {
        var responseTopic = $"chargers/{chargerCode}/qr/token";
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct);

        if (charger == null)
        {
            await PublishAsync(responseTopic, new QrTokenResponseMsg(
                Status: "ERROR",
                Message: "ChargerCode không tồn tại.",
                RequestId: msg.RequestId,
                ChargerCode: chargerCode,
                QrCodeData: null,
                ServerTime: DateTimeOffset.UtcNow,
                ExpiresAt: null,
                TtlSeconds: null), ct);
            return;
        }

        var token = _qrTokenService.Generate(charger.ChargerCode);
        await PublishAsync(responseTopic, new QrTokenResponseMsg(
            Status: "SUCCESS",
            Message: null,
            RequestId: msg.RequestId,
            ChargerCode: token.ChargerCode,
            QrCodeData: token.QrCodeData,
            ServerTime: token.IssuedAt,
            ExpiresAt: token.ExpiresAt,
            TtlSeconds: token.TtlSeconds), ct);
    }

    private Task PublishAsync(string topic, QrTokenResponseMsg response, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(response, JsonOpts);
        return _mqttPublisher.PublishAsync(topic, payload, ct);
    }
}
