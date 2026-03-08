namespace Backend.Infrastructure.Messaging.Mqtt;

public class MqttOptions
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 1883;
    public string ClientId { get; set; } = "backend-api";
    public string TopicPrefix { get; set; } = "chargers";
    public bool UseTls { get; set; } = false;
    public string? Username { get; set; }
    public string? Password { get; set; }
}