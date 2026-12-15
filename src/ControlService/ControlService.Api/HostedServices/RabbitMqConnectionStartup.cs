using ControlService.Infrastructure.Messaging;

namespace ControlService.Api.HostedServices;

public sealed class RabbitMqConnectionStartup : IHostedService
{
    private readonly RabbitMqConnection _connection;

    public RabbitMqConnectionStartup(
        RabbitMqConnection connection)
    {
        _connection = connection;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return _connection.ConnectAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}