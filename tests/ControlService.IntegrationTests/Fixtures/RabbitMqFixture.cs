using ControlService.Infrastructure.Messaging;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DroneWorker.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shared.Contracts.Messaging;

namespace ControlService.IntegrationTests.Fixtures;

public class RabbitMqFixture : IAsyncLifetime
{
    private const string UserName = "publisher-tests";

    private readonly string _password = Guid.NewGuid().ToString("N");
    private readonly IContainer _container;

    public RabbitMqFixture()
    {
        _container = new ContainerBuilder("rabbitmq:4.2.9-management-alpine")
            .WithEnvironment("RABBITMQ_DEFAULT_USER", UserName)
            .WithEnvironment("RABBITMQ_DEFAULT_PASS", _password)
            .WithResourceMapping(
                "[rabbitmq_management,rabbitmq_mqtt]."u8.ToArray(),
                FilePath.Of("/etc/rabbitmq/enabled_plugins"))
            .WithPortBinding(5672, true)
            .WithPortBinding(1883, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilMessageIsLogged("Server startup complete"))
            .Build();
    }

    public async Task InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await _container.StartAsync(timeout.Token);
    }

    public RabbitMqConnection CreateConnection()
    {
        var options = new RabbitMqOptions
        {
            HostName = _container.Hostname,
            Port = _container.GetMappedPublicPort(5672),
            UserName = UserName,
            Password = _password
        };

        return new RabbitMqConnection(
            Options.Create(options),
            NullLogger<RabbitMqConnection>.Instance);
    }

    public MqttConnection CreateWorker(
        Guid droneId,
        IMessageHandler? handler = null)
    {
        var options = new MqttOptions
        {
            HostName = _container.Hostname,
            Port = _container.GetMappedPublicPort(1883),
            UserName = UserName,
            Password = _password,
            ClientId = "worker-tests",
            DroneId = droneId
        };

        return new MqttConnection(
            Options.Create(options), NullLogger<MqttConnection>.Instance, handler);
    }

    public async Task RestartBrokerAsync(CancellationToken cancellationToken)
    {
        var stop = await _container.ExecAsync(
            ["rabbitmqctl", "stop_app"], cancellationToken);
        Assert.Equal(0, stop.ExitCode);

        var start = await _container.ExecAsync(
            ["rabbitmqctl", "start_app"], cancellationToken);
        Assert.Equal(0, start.ExitCode);
    }

    public async Task CloseConnectionsAsync(CancellationToken cancellationToken)
    {
        var result = await _container.ExecAsync(
            ["rabbitmqctl", "close_all_connections", "-p", "/", "Recovery test"],
            cancellationToken);

        Assert.Equal(0, result.ExitCode);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
