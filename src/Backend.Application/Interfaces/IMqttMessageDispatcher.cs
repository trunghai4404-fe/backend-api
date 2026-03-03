public interface IMqttMessageDispatcher
{
    Task DispatchAsync(string topic, string payload, CancellationToken ct);
}