using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shared.Contracts.Messaging;

namespace ControlService.Infrastructure.Messaging;

public sealed class RabbitMqTopology
{
    private readonly RabbitMqConnection _connection;
    private readonly ILogger<RabbitMqTopology> _logger;

    public RabbitMqTopology(
        RabbitMqConnection connection,
        ILogger<RabbitMqTopology> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var channel =
            await _connection.Connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: MessagingTopology.EventsQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: MessagingTopology.EventsQueue,
            exchange: MessagingTopology.ExchangeName,
            routingKey: MessagingTopology.EventsBindingKey,
            arguments: null,
            cancellationToken: cancellationToken);

        var telemetryArguments = new Dictionary<string, object?>
        {
            ["x-message-ttl"] =
                MessagingTopology.TelemetryTtlMilliseconds
        };

        await channel.QueueDeclareAsync(
            queue: MessagingTopology.TelemetryQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: telemetryArguments,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: MessagingTopology.TelemetryQueue,
            exchange: MessagingTopology.ExchangeName,
            routingKey: MessagingTopology.TelemetryBindingKey,
            arguments: null,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "RabbitMQ topology initialized. Queues: {EventsQueue}, {TelemetryQueue}",
            MessagingTopology.EventsQueue,
            MessagingTopology.TelemetryQueue);
    }
}