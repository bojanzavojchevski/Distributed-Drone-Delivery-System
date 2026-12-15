using DroneWorker.Infrastructure.Messaging;

namespace DroneWorker.Host.HostedServices;

public sealed class MqttConnectionStartup : IHostedService
{
    private readonly MqttConnection _connection;

    public MqttConnectionStartup(MqttConnection connection)
    {
        _connection = connection;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return _connection.ConnectAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return _connection.DisconnectAsync(cancellationToken);
    }
}