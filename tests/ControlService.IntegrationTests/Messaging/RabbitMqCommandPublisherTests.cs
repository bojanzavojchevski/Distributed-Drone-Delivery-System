using System.Text.Json;
using ControlService.Infrastructure.Messaging;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;

namespace ControlService.IntegrationTests.Messaging;

public class RabbitMqCommandPublisherTests
    : IClassFixture<RabbitMqFixture>, IAsyncLifetime
{
    private readonly RabbitMqFixture _fixture;
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqCommandPublisher _publisher;
    private readonly Guid _droneId = Guid.NewGuid();

    public RabbitMqCommandPublisherTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
        _connection = fixture.CreateConnection();
        _publisher = new RabbitMqCommandPublisher(
            _connection,
            NullLogger<RabbitMqCommandPublisher>.Instance);
    }

    public Task InitializeAsync()
    {
        return _connection.ConnectAsync();
    }

    [Fact]
    public async Task PublishAsync_ShouldRouteAllFourCommands()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        await AssertPublishedAsync(new AssignMission(
            _droneId, Guid.NewGuid(), Guid.NewGuid(), 1,
            new PositionDto(2, 3), new PositionDto(8, 7)));

        await AssertPublishedAsync(new RequestStatus(_droneId));
        await AssertPublishedAsync(new ResumeMission(
            _droneId, Guid.NewGuid(), Guid.NewGuid(), 1));
        await AssertPublishedAsync(new InjectLowBattery(_droneId, 15));

        async Task AssertPublishedAsync<TPayload>(TPayload command)
            where TPayload : notnull
        {
            var envelope = MessageSerializer.Create(
                command, DateTimeOffset.UtcNow, Guid.NewGuid());

            await _publisher.PublishAsync(envelope);

            var message = await channel.BasicGetAsync(queue, autoAck: true);

            Assert.NotNull(message);
            Assert.Equal("amq.topic", message.Exchange);
            Assert.Equal($"ddd.drone.{_droneId:D}.commands", message.RoutingKey);
            Assert.Equal(MessageSerializer.Serialize(envelope), message.Body.ToArray());

            var properties = message.BasicProperties;
            Assert.True(properties.Persistent);
            Assert.Equal("application/json", properties.ContentType);
            Assert.Equal("utf-8", properties.ContentEncoding);
            Assert.Equal(envelope.MessageId.ToString("D"), properties.MessageId);
            Assert.Equal(envelope.CorrelationId?.ToString("D"), properties.CorrelationId);
            Assert.Equal(envelope.MessageType, properties.Type);
        }
    }

    [Fact]
    public async Task PublishAsync_WhenUnroutable_ShouldAllowRetryWithSameEnvelope()
    {
        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        var exception = await Assert.ThrowsAsync<PublishReturnException>(
            () => _publisher.PublishAsync(envelope));

        Assert.True(exception.IsReturn);
        Assert.Equal("amq.topic", exception.Exchange);
        Assert.Equal($"ddd.drone.{_droneId:D}.commands", exception.RoutingKey);

        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        await _publisher.PublishAsync(envelope);

        var message = await channel.BasicGetAsync(queue, autoAck: true);

        Assert.NotNull(message);
        Assert.Equal(MessageSerializer.Serialize(envelope), message.Body.ToArray());
        Assert.Equal(envelope.MessageId.ToString("D"), message.BasicProperties.MessageId);
        Assert.Null(message.BasicProperties.CorrelationId);
        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task PublishAsync_WhenQueueRejectsCommand_ShouldReportNegativeAcknowledgement()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel, new Dictionary<string, object?>
        {
            ["x-max-length"] = 1,
            ["x-overflow"] = "reject-publish"
        });

        var first = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);
        var second = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await _publisher.PublishAsync(first);

        var exception = await Assert.ThrowsAsync<PublishException>(
            () => _publisher.PublishAsync(second));

        Assert.False(exception.IsReturn);

        var message = await channel.BasicGetAsync(queue, autoAck: true);

        Assert.NotNull(message);
        Assert.Equal(first.MessageId.ToString("D"), message.BasicProperties.MessageId);
        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task PublishAsync_WithInvalidCommandOrEvent_ShouldNotPublish()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        var command = MessageSerializer.Create(
            new InjectLowBattery(_droneId, 15), DateTimeOffset.UtcNow);

        var invalid = command with { Payload = new InjectLowBattery(_droneId, 101) };

        var droneReady = MessageSerializer.Create(
            new DroneReady(_droneId, new PositionDto(1, 2), 100, 1),
            DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<JsonException>(
            () => _publisher.PublishAsync(invalid));

        await Assert.ThrowsAsync<ArgumentException>(
            () => _publisher.PublishAsync(droneReady));

        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task PublishAsync_WhenCancelled_ShouldNotPublish()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _publisher.PublishAsync(envelope, new CancellationToken(true)));

        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task PublishAsync_WhenCalledConcurrently_ShouldDeliverEachCommand()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        var commands = Enumerable.Range(0, 20)
            .Select(i => MessageSerializer.Create(
                new InjectLowBattery(_droneId, i), DateTimeOffset.UtcNow))
            .ToList();

        await Task.WhenAll(commands.Select(command => _publisher.PublishAsync(command)));

        var expected = commands.ToDictionary(command => command.MessageId);

        for (var i = 0; i < commands.Count; i++)
        {
            var message = await channel.BasicGetAsync(queue, autoAck: true);

            Assert.NotNull(message);

            var received = MessageSerializer.Deserialize<InjectLowBattery>(
                message.Body.Span);

            Assert.True(expected.Remove(received.MessageId, out var original));
            Assert.Equal(original, received);
        }

        Assert.Empty(expected);
        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task PublishAsync_AfterConnectionRecovery_ShouldPublishAgain()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var recovered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _connection.Connection.RecoverySucceededAsync += (_, _) =>
        {
            recovered.TrySetResult();
            return Task.CompletedTask;
        };

        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        var first = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await _publisher.PublishAsync(first, timeout.Token);
        Assert.NotNull(await channel.BasicGetAsync(queue, autoAck: true));

        await _fixture.CloseConnectionsAsync(timeout.Token);
        await recovered.Task.WaitAsync(timeout.Token);

        var second = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await _publisher.PublishAsync(second, timeout.Token);

        var message = await channel.BasicGetAsync(queue, autoAck: true);

        Assert.NotNull(message);
        Assert.Equal(second.MessageId.ToString("D"), message.BasicProperties.MessageId);
        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    [Fact]
    public async Task DisposeAsync_DuringPublish_ShouldFinishPublishingAndRejectNewCommands()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync();
        var queue = await BindCommandQueueAsync(channel);

        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        var publish = _publisher.PublishAsync(envelope);
        var dispose = _publisher.DisposeAsync();

        await publish;
        await dispose;

        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => _publisher.PublishAsync(envelope));

        Assert.NotNull(await channel.BasicGetAsync(queue, autoAck: true));
        Assert.Null(await channel.BasicGetAsync(queue, autoAck: true));
    }

    private async Task<string> BindCommandQueueAsync(
        IChannel channel,
        IDictionary<string, object?>? arguments = null)
    {
        var queue = await channel.QueueDeclareAsync(
            queue: $"publisher-tests-{_droneId:N}",
            durable: false,
            exclusive: true,
            autoDelete: true,
            arguments: arguments);

        await channel.QueueBindAsync(
            queue: queue.QueueName,
            exchange: "amq.topic",
            routingKey: $"ddd.drone.{_droneId:D}.commands");

        return queue.QueueName;
    }

    public async Task DisposeAsync()
    {
        await _publisher.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
