using ControlService.Infrastructure.Messaging;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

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
            .WithPortBinding(5672, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilMessageIsLogged("Server startup complete"))
            .Build();
    }

    public Task InitializeAsync()
    {
        return _container.StartAsync();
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
