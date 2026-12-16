using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ControlService.Infrastructure.Messaging;

public sealed class RabbitMqConnection : IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqConnection> _logger;

    private IConnection? _connection;
    private volatile bool _recovering;

    public RabbitMqConnection(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConnection> logger)
    {
        var settings = options.Value;

        _logger = logger;

        _factory = new ConnectionFactory
        {
            HostName = settings.HostName,
            Port = settings.Port,
            VirtualHost = settings.VirtualHost,
            UserName = settings.UserName,
            Password = settings.Password,

            ClientProvidedName = "control-service",

            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };
    }

    internal bool IsRecovering => _recovering;

    public IConnection Connection =>
        _connection ?? throw new InvalidOperationException(
            "RabbitMQ connection has not been initialized.");

    public async Task ConnectAsync(
        CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            return;
        }

        var connection = await _factory.CreateConnectionAsync(
            cancellationToken);

        // The connection can reopen before its channels finish recovering.
        connection.ConnectionShutdownAsync += (_, _) =>
        {
            _recovering = true;
            return Task.CompletedTask;
        };

        connection.RecoverySucceededAsync += (_, _) =>
        {
            _recovering = false;
            return Task.CompletedTask;
        };

        _connection = connection;

        _logger.LogInformation(
            "Connected to RabbitMQ at {HostName}:{Port}",
            _factory.HostName,
            _factory.Port);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}