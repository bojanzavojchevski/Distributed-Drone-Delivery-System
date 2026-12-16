using ControlService.Application.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Shared.Contracts.Commands;
using Shared.Contracts.Messaging;

namespace ControlService.Infrastructure.Messaging;

public sealed class RabbitMqCommandPublisher : ICommandPublisher, IAsyncDisposable
{
    private readonly RabbitMqConnection _connection;
    private readonly ILogger<RabbitMqCommandPublisher> _logger;
    private readonly SemaphoreSlim _channelLock = new(1, 1);

    private IChannel? _channel;
    private volatile bool _disposed;

    public RabbitMqCommandPublisher(
        RabbitMqConnection connection,
        ILogger<RabbitMqCommandPublisher> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    public async Task PublishAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = MessageSerializer.Serialize(envelope);

        var droneId = envelope.Payload switch
        {
            AssignMission command => command.DroneId,
            RequestStatus command => command.DroneId,
            ResumeMission command => command.DroneId,
            InjectLowBattery command => command.DroneId,
            _ => throw new ArgumentException(
                "Only drone commands can be published.",
                nameof(envelope))
        };

        var routingKey = MessagingTopology.GetCommandRoutingKey(droneId);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            Persistent = true,
            MessageId = envelope.MessageId.ToString("D"),
            CorrelationId = envelope.CorrelationId?.ToString("D"),
            Type = envelope.MessageType
        };

        await _channelLock.WaitAsync(cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var channel = await GetChannelAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await channel.BasicPublishAsync(
                    exchange: MessagingTopology.ExchangeName,
                    routingKey: routingKey,
                    mandatory: true,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: cancellationToken);
            }
            catch (PublishException exception)
            {
                _logger.LogWarning(
                    "RabbitMQ {Outcome} command {MessageId} for {RoutingKey}",
                    exception.IsReturn ? "returned" : "rejected",
                    envelope.MessageId,
                    routingKey);

                throw;
            }
            catch (Exception)
            {
                _logger.LogWarning(
                    "Publish outcome unknown for command {MessageId} on {RoutingKey}",
                    envelope.MessageId,
                    routingKey);

                throw;
            }
        }
        finally
        {
            _channelLock.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(
        CancellationToken cancellationToken)
    {
        var connection = _connection.Connection;
        var openChannel = _channel is { IsOpen: true } ? _channel : null;

        if (!connection.IsOpen || _connection.IsRecovering)
        {
            throw new InvalidOperationException(
                "RabbitMQ connection is unavailable.");
        }

        if (openChannel is not null)
        {
            return openChannel;
        }

        await DisposeChannelAsync();

        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await connection.CreateChannelAsync(
            options, cancellationToken);

        return _channel;
    }

    private async ValueTask DisposeChannelAsync()
    {
        if (_channel is not null)
        {
            var channel = _channel;
            _channel = null;
            await channel.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        await _channelLock.WaitAsync();

        try
        {
            await DisposeChannelAsync();
        }
        finally
        {
            _channelLock.Release();
        }
    }
}
