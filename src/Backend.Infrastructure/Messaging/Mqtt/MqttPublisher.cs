using Backend.Application.Interfaces;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Extensions.ManagedClient;

namespace Backend.Infrastructure.Messaging.Mqtt;

public class MqttPublisher : IMqttPublisher
{
    private readonly IManagedMqttClient _client;
    private readonly MqttOptions _opt;

    public MqttPublisher(IManagedMqttClient client, IOptions<MqttOptions> opt)
    {
        _client = client;
        _opt = opt.Value;
    }

    public async Task PublishAsync(string topic, string payload, CancellationToken ct)
    {
        var msg = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await _client.EnqueueAsync(msg);
    }
}