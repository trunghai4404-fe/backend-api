public interface IMqttPublisher
{
    Task PublishAsync(string topic, string payload, CancellationToken ct);
}