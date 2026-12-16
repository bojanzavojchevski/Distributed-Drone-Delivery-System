using ControlService.Infrastructure.Messaging;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;

namespace ControlService.IntegrationTests.Messaging;

public class RabbitMqConsumerTests : IClassFixture<RabbitMqFixture>, IAsyncLifetime
{
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqConsumer _consumer;
    private readonly CancellationTokenSource _timeout = new(TimeSpan.FromSeconds(30));
    private readonly Guid _droneId = Guid.NewGuid();

    public RabbitMqConsumerTests(RabbitMqFixture fixture)
    {
        _connection = fixture.CreateConnection();
        _consumer = new RabbitMqConsumer(
            _connection, NullLogger<RabbitMqConsumer>.Instance);
    }

    public async Task InitializeAsync()
    {
        await _connection.ConnectAsync(_timeout.Token);
        var topology = new RabbitMqTopology(
            _connection, NullLogger<RabbitMqTopology>.Instance);
        await topology.InitializeAsync(_timeout.Token);
    }

    [Fact]
    public async Task ConsumeEventsAsync_WhenHandlerFails_ShouldReturnUnacknowledgedEvent()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync(
            cancellationToken: _timeout.Token);

        var body = CreateEvent();
        await PublishAsync(channel, body);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _consumer.ConsumeEventsAsync(
                new TestMessageHandler((_, _) => throw new InvalidOperationException("Processing failed.")),
                _timeout.Token));

        var message = await channel.BasicGetAsync(
            MessagingTopology.EventsQueue, autoAck: true, _timeout.Token);

        Assert.NotNull(message);
        Assert.True(message.Redelivered);
        Assert.Equal(body, message.Body.ToArray());
    }

    [Fact]
    public async Task ConsumeEventsAsync_WhenInterrupted_ShouldRecoverOnlyUnfinishedEvent()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync(
            cancellationToken: _timeout.Token);

        var first = CreateEvent();
        var last = CreateEvent();
        await PublishAsync(channel, "{"u8.ToArray());
        await PublishAsync(channel, MessageSerializer.Serialize(MessageSerializer.Create(
            new DroneReady(Guid.NewGuid(), new PositionDto(2, 3), 90, 1), DateTimeOffset.UtcNow)));
        await PublishAsync(channel, first);
        await PublishAsync(channel, last);

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(_timeout.Token);
        var received = new List<byte[]>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _consumer.ConsumeEventsAsync(new TestMessageHandler((message, _) =>
            {
                var envelope = Assert.IsType<MessageEnvelope<DroneReady>>(message);
                var body = MessageSerializer.Serialize(envelope);
                received.Add(body);

                if (body.AsSpan().SequenceEqual(last))
                {
                    stop.Cancel();
                }

                return Task.CompletedTask;
            }), stop.Token));

        Assert.False(_timeout.IsCancellationRequested);
        Assert.Equal(new[] { first, last }, received);

        var message = await channel.BasicGetAsync(
            MessagingTopology.EventsQueue, autoAck: true, _timeout.Token);

        Assert.NotNull(message);
        Assert.True(message.Redelivered);
        Assert.Equal(last, message.Body.ToArray());
        Assert.Null(await channel.BasicGetAsync(
            MessagingTopology.EventsQueue, autoAck: true, _timeout.Token));
    }

    private byte[] CreateEvent()
    {
        return MessageSerializer.Serialize(MessageSerializer.Create(
            new DroneReady(_droneId, new PositionDto(2, 3), 90, 1),
            DateTimeOffset.UtcNow));
    }

    private async Task PublishAsync(IChannel channel, byte[] body)
    {
        await channel.BasicPublishAsync(
            MessagingTopology.ExchangeName, $"ddd.drone.{_droneId:D}.events",
            body, _timeout.Token);
    }

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        _timeout.Dispose();
    }
}
