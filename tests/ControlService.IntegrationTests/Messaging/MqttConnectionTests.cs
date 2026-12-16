using ControlService.Infrastructure.Messaging;
using ControlService.IntegrationTests.Fixtures;
using DroneWorker.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;

namespace ControlService.IntegrationTests.Messaging;

public class MqttConnectionTests : IClassFixture<RabbitMqFixture>
{
    private readonly RabbitMqFixture _fixture;
    private readonly Guid _droneId = Guid.NewGuid();

    public MqttConnectionTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConnectAsync_WhenCalledTwice_ShouldReceiveCommandOnce()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var received = new TaskCompletionSource<object>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var count = 0;

        await using var worker = _fixture.CreateWorker(_droneId, new TestMessageHandler((envelope, _) =>
        {
            Interlocked.Increment(ref count);
            received.TrySetResult(envelope);
            return Task.CompletedTask;
        }));

        await Task.WhenAll(worker.ConnectAsync(timeout.Token), worker.ConnectAsync(timeout.Token));

        await using var connection = _fixture.CreateConnection();
        await connection.ConnectAsync(timeout.Token);
        await using var publisher = new RabbitMqCommandPublisher(
            connection, NullLogger<RabbitMqCommandPublisher>.Instance);
        var command = MessageSerializer.Create(new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await publisher.PublishAsync(command, timeout.Token);

        Assert.Equal(command, await received.Task.WaitAsync(timeout.Token));
        await worker.DisconnectAsync(timeout.Token);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task ConnectAsync_AfterHandlerFailure_ShouldRedeliverUnacknowledgedCommand()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var failed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        await using var worker = _fixture.CreateWorker(_droneId, new TestMessageHandler((_, _) =>
        {
            failed.TrySetResult();
            throw new InvalidOperationException("Processing failed.");
        }));

        await worker.ConnectAsync(timeout.Token);
        await using var connection = _fixture.CreateConnection();
        await connection.ConnectAsync(timeout.Token);
        await using var publisher = new RabbitMqCommandPublisher(
            connection, NullLogger<RabbitMqCommandPublisher>.Instance);
        var command = MessageSerializer.Create(new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await publisher.PublishAsync(command, timeout.Token);
        await failed.Task.WaitAsync(timeout.Token);
        await worker.DisconnectAsync(timeout.Token);

        var received = new TaskCompletionSource<object>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        await using var resumed = _fixture.CreateWorker(_droneId, new TestMessageHandler((message, _) =>
        {
            received.TrySetResult(message);
            return Task.CompletedTask;
        }));

        await resumed.ConnectAsync(timeout.Token);
        Assert.Equal(command, await received.Task.WaitAsync(timeout.Token));
    }

    [Fact]
    public async Task ConnectAsync_WithoutHandler_ShouldPublishEventsWithoutSubscribing()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var worker = _fixture.CreateWorker(_droneId);
        await worker.ConnectAsync(timeout.Token);

        await using var connection = _fixture.CreateConnection();
        await connection.ConnectAsync(timeout.Token);
        await using var commands = new RabbitMqCommandPublisher(
            connection, NullLogger<RabbitMqCommandPublisher>.Instance);
        var command = MessageSerializer.Create(new RequestStatus(_droneId), DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<PublishReturnException>(() =>
            commands.PublishAsync(command, timeout.Token));

        var topology = new RabbitMqTopology(connection, NullLogger<RabbitMqTopology>.Instance);
        await topology.InitializeAsync(timeout.Token);
        var publisher = new MqttPublisher(worker);
        var envelope = MessageSerializer.Create(
            new DroneReady(_droneId, new PositionDto(2, 3), 90, 1), DateTimeOffset.UtcNow);

        await publisher.PublishEventAsync(envelope, timeout.Token);

        await using var channel = await connection.Connection.CreateChannelAsync(
            cancellationToken: timeout.Token);
        var message = await channel.BasicGetAsync(
            MessagingTopology.EventsQueue, autoAck: true, timeout.Token);

        Assert.NotNull(message);
        Assert.True(message.BasicProperties.Persistent);
        Assert.Equal(MessageSerializer.Serialize(envelope), message.Body.ToArray());
    }
}
