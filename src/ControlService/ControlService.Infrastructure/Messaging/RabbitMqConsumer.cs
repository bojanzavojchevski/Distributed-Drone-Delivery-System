using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts.Messaging;

namespace ControlService.Infrastructure.Messaging;

public sealed class RabbitMqConsumer
{
    private readonly RabbitMqConnection _connection;
    private readonly ILogger<RabbitMqConsumer> _logger;

    public RabbitMqConsumer(
        RabbitMqConnection connection,
        ILogger<RabbitMqConsumer> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    public Task ConsumeEventsAsync(
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        return ConsumeAsync(MessagingTopology.EventsQueue, handler, cancellationToken);
    }

    public Task ConsumeTelemetryAsync(
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        return ConsumeAsync(MessagingTopology.TelemetryQueue, handler, cancellationToken);
    }

    private async Task ConsumeAsync(
        string queue,
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = _connection.Connection;

        if (!connection.IsOpen || _connection.IsRecovering)
        {
            throw new InvalidOperationException("RabbitMQ connection is unavailable.");
        }

        while (true)
        {
            await ConsumeChannelAsync(connection, queue, handler, cancellationToken);

            _logger.LogWarning("RabbitMQ cancelled {Queue}, waiting to resubscribe", queue);

            do
            {
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
            while (!connection.IsOpen || _connection.IsRecovering);
        }
    }

    private async Task ConsumeChannelAsync(
        IConnection connection,
        string queue,
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);

        await channel.BasicQosAsync(
            prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken);

        var stopped = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.UnregisteredAsync += (_, _) =>
        {
            stopped.TrySetResult();
            return Task.CompletedTask;
        };

        consumer.ShutdownAsync += (_, _) =>
        {
            if (connection.IsOpen && !_connection.IsRecovering)
            {
                stopped.TrySetException(new InvalidOperationException(
                    $"RabbitMQ closed the consumer channel for {queue}."));
            }

            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            if (stopped.Task.IsCompleted || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                var body = delivery.Body.ToArray();
                var valid = queue == MessagingTopology.EventsQueue
                    ? await MessageRouter.RouteEventAsync(
                        delivery.RoutingKey, body, handler, cancellationToken)
                    : await MessageRouter.RouteTelemetryAsync(
                        delivery.RoutingKey, body, handler, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                if (!valid)
                {
                    _logger.LogWarning("Rejecting invalid message on {Queue}", queue);
                    await channel.BasicRejectAsync(
                        delivery.DeliveryTag, requeue: false, cancellationToken);
                    return;
                }

                await channel.BasicAckAsync(
                    delivery.DeliveryTag, multiple: false, cancellationToken);
            }
            catch (Exception exception)
            {
                stopped.TrySetException(exception);
            }
        };

        await channel.BasicConsumeAsync(
            queue, autoAck: false, consumer, cancellationToken);

        await stopped.Task.WaitAsync(cancellationToken);
    }
}
