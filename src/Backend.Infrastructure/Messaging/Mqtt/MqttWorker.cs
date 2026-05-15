using System.Text;
using Backend.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Packets;

namespace Backend.Infrastructure.Messaging.Mqtt;

public class MqttWorker : BackgroundService
{
    private readonly ILogger<MqttWorker> _log;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IManagedMqttClient _client;
    private readonly MqttOptions _opt;

    public MqttWorker(
        ILogger<MqttWorker> log,
        IServiceScopeFactory scopeFactory,
        IManagedMqttClient client,
        IOptions<MqttOptions> opt)
    {
        _log = log;
        _scopeFactory = scopeFactory;
        _client = client;
        _opt = opt.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // MQTTnet 4.x sử dụng ApplicationMessageReceivedAsync
        _client.ApplicationMessageReceivedAsync += async e =>
        {
            try
            {
                var topic = e.ApplicationMessage.Topic;
                // Sử dụng Encoding.UTF8 để đọc payload
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);

                _log.LogDebug("MQTT Received: {Topic} - {Payload}", topic, payload);

                using var scope = _scopeFactory.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<IMqttMessageDispatcher>();
                await dispatcher.DispatchAsync(topic, payload, stoppingToken);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "MQTT message handling failed.");
            }
        };

        var builder = new MqttClientOptionsBuilder()
            .WithClientId(_opt.ClientId)
            .WithTcpServer(_opt.Host, _opt.Port)
            .WithCleanSession();

        // Gắn credentials nếu broker yêu cầu xác thực
        if (!string.IsNullOrEmpty(_opt.Username))
            builder = builder.WithCredentials(_opt.Username, _opt.Password);

        var managedOptions = new ManagedMqttClientOptionsBuilder()
            .WithClientOptions(builder.Build())
            .WithAutoReconnectDelay(TimeSpan.FromSeconds(2))
            .Build();

        await _client.StartAsync(managedOptions);

        // Đăng ký các topic wildcard để hứng dữ liệu từ ESP32
        var topicRoot = _opt.TopicPrefix.Trim('/');

        var filters = new List<MqttTopicFilter>
        {
            new MqttTopicFilterBuilder().WithTopic($"{topicRoot}/+/heartbeat").Build(),
            new MqttTopicFilterBuilder().WithTopic($"{topicRoot}/+/telemetry").Build(),
            new MqttTopicFilterBuilder().WithTopic($"{topicRoot}/+/commands/ack").Build(),
            new MqttTopicFilterBuilder().WithTopic($"{topicRoot}/+/qr/request").Build()
        };

        await _client.SubscribeAsync(filters);

        _log.LogInformation("MQTT worker started on {Host}:{Port}. Monitoring: {Root}/+/...", _opt.Host, _opt.Port, topicRoot);

        // Đợi cho đến khi BackgroundService dừng
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
