using ControlService.Infrastructure.Messaging;

namespace ControlService.Api.HostedServices;

public sealed class RabbitMqConnectionStartup : IHostedService
{
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqTopology _topology;

    public RabbitMqConnectionStartup(
        RabbitMqConnection connection,
        RabbitMqTopology topology)
    {
        _connection = connection;
        _topology = topology;
    }

    public async Task StartAsync(
        CancellationToken cancellationToken)
    {
        await _connection.ConnectAsync(cancellationToken);

        await _topology.InitializeAsync(cancellationToken);
    }

    public Task StopAsync(
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}