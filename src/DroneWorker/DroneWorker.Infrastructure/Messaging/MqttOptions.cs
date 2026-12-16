namespace DroneWorker.Infrastructure.Messaging;

public sealed class MqttOptions
{
    public const string SectionName = "Mqtt";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public Guid DroneId { get; set; }
    public string ClientId { get; set; } = string.Empty;
}