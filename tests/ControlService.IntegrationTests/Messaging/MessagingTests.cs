using System.Text;
using System.Threading.Channels;
using ControlService.Infrastructure.Messaging;
using ControlService.IntegrationTests.Fixtures;
using DroneWorker.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;
using Shared.Contracts.Telemetry;

namespace ControlService.IntegrationTests.Messaging;

public class MessagingTests : IClassFixture<RabbitMqFixture>, IAsyncLifetime
{
    private readonly RabbitMqFixture _fixture;
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqCommandPublisher _commands;
    private readonly RabbitMqConsumer _consumer;
    private readonly RabbitMqTopology _topology;
    private readonly CancellationTokenSource _timeout = new(TimeSpan.FromSeconds(60));
    private readonly Guid _droneId = Guid.NewGuid();
    private readonly PositionDto _position = new(2, 3);

    private CancellationToken Token => _timeout.Token;

    public MessagingTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
        _connection = fixture.CreateConnection();
        _commands = new RabbitMqCommandPublisher(
            _connection, NullLogger<RabbitMqCommandPublisher>.Instance);
        _consumer = new RabbitMqConsumer(
            _connection, NullLogger<RabbitMqConsumer>.Instance);
        _topology = new RabbitMqTopology(
            _connection, NullLogger<RabbitMqTopology>.Instance);
    }

    public async Task InitializeAsync()
    {
        await _connection.ConnectAsync(Token);
        await _topology.InitializeAsync(Token);

        // Only the disposable class fixture shares these queues between tests.
        await using var channel = await _connection.Connection.CreateChannelAsync(
            cancellationToken: Token);
        await channel.QueuePurgeAsync(MessagingTopology.EventsQueue, Token);
        await channel.QueuePurgeAsync(MessagingTopology.TelemetryQueue, Token);
    }

    [Fact]
    public async Task PublishAsync_WithTwoWorkers_ShouldRouteAllCommandsAndPreserveDuplicates()
    {
        var otherId = Guid.NewGuid();
        var first = Channel.CreateUnbounded<object>();
        var second = Channel.CreateUnbounded<object>();
        await using var worker = _fixture.CreateWorker(_droneId, Record(first));
        await using var other = _fixture.CreateWorker(otherId, Record(second));

        await Task.WhenAll(worker.ConnectAsync(Token), other.ConnectAsync(Token));

        var assign = Create(new AssignMission(
            _droneId, Guid.NewGuid(), Guid.NewGuid(), 1, _position, new PositionDto(5, 6)));
        var status = Create(new RequestStatus(otherId));
        var resume = Create(new ResumeMission(
            _droneId, assign.Payload.DeliveryId, assign.Payload.AssignmentId, 1));
        var battery = Create(new InjectLowBattery(otherId, 12));

        await _commands.PublishAsync(assign, Token);
        await _commands.PublishAsync(status, Token);
        await _commands.PublishAsync(resume, Token);
        await _commands.PublishAsync(battery, Token);
        await _commands.PublishAsync(assign, Token);

        Assert.Equal(assign, await first.Reader.ReadAsync(Token));
        Assert.Equal(resume, await first.Reader.ReadAsync(Token));
        Assert.Equal(assign, await first.Reader.ReadAsync(Token));
        Assert.Equal(status, await second.Reader.ReadAsync(Token));
        Assert.Equal(battery, await second.Reader.ReadAsync(Token));
        Assert.False(first.Reader.TryRead(out _));
        Assert.False(second.Reader.TryRead(out _));
    }

    [Fact]
    public async Task PublishAsync_WithOfflineWorker_ShouldResumeOnlyItsSession()
    {
        var otherId = Guid.NewGuid();
        var first = Channel.CreateUnbounded<object>();
        var second = Channel.CreateUnbounded<object>();
        await using var worker = _fixture.CreateWorker(_droneId, Record(first));
        await using var other = _fixture.CreateWorker(otherId, Record(second));
        await worker.ConnectAsync(Token);
        await other.ConnectAsync(Token);
        await worker.DisconnectAsync(Token);

        var offline = Create(new RequestStatus(_droneId));
        var online = Create(new RequestStatus(otherId));
        await _commands.PublishAsync(offline, Token);
        await _commands.PublishAsync(online, Token);
        Assert.Equal(online, await second.Reader.ReadAsync(Token));

        await using var resumed = _fixture.CreateWorker(_droneId, Record(first));
        await resumed.ConnectAsync(Token);
        Assert.Equal(offline, await first.Reader.ReadAsync(Token));
    }

    [Fact]
    public async Task PublishAsync_ShouldDeliverTypedEventsAndTelemetrySeparately()
    {
        await _topology.InitializeAsync(Token);
        await using var worker = _fixture.CreateWorker(_droneId);
        await worker.ConnectAsync(Token);
        var publisher = new MqttPublisher(worker);
        var events = Channel.CreateUnbounded<object>();
        var telemetry = Channel.CreateUnbounded<object>();
        var deliveryId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var consumeEvents = _consumer.ConsumeEventsAsync(Record(events), stop.Token);
        var consumeTelemetry = _consumer.ConsumeTelemetryAsync(Record(telemetry), stop.Token);

        try
        {
            await AssertEventAsync(new DroneReady(_droneId, _position, 95, 1));
            await AssertEventAsync(new MissionAccepted(_droneId, deliveryId, assignmentId, 1, 1));
            await AssertEventAsync(new MissionRejected(_droneId, deliveryId, assignmentId, 1, 1, "Busy"));
            await AssertEventAsync(new PackagePickedUp(_droneId, deliveryId, assignmentId, 1, 2, _position));
            await AssertEventAsync(new DeliveryCompleted(_droneId, deliveryId, assignmentId, 1, 3, _position));
            await AssertEventAsync(new PackageReleased(
                _droneId, deliveryId, assignmentId, 1, 3, _position, "Low battery"));
            await AssertEventAsync(new MissionFailed(
                _droneId, deliveryId, assignmentId, 1, 4, "Unavailable", false, null));
            await AssertEventAsync(new DroneStatusReported(
                _droneId, _position, 95, DroneReportedStatusDto.Idle, 1,
                null, null, null, null, null, null, null));

            var report = CreateTelemetry();
            await publisher.PublishTelemetryAsync(report, Token);
            Assert.Equal(report, await telemetry.Reader.ReadAsync(Token));
            Assert.False(events.Reader.TryRead(out _));
        }
        finally
        {
            stop.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consumeEvents);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consumeTelemetry);
        }

        async Task AssertEventAsync<TPayload>(TPayload payload) where TPayload : notnull
        {
            var envelope = Create(payload);
            await publisher.PublishEventAsync(envelope, Token);
            Assert.Equal(envelope, await events.Reader.ReadAsync(Token));
        }
    }

    [Fact]
    public async Task ReceiveAsync_WithInvalidCommands_ShouldSkipInvalidInputAndContinue()
    {
        var received = Channel.CreateUnbounded<object>();
        await using var worker = _fixture.CreateWorker(_droneId, Record(received));
        await worker.ConnectAsync(Token);
        var valid = Create(new RequestStatus(_droneId));
        var json = Encoding.UTF8.GetString(MessageSerializer.Serialize(valid));
        var unsupported = json.Replace("\"schemaVersion\":1", "\"schemaVersion\":2");

        await using var channel = await _connection.Connection.CreateChannelAsync(
            cancellationToken: Token);

        await SendAsync("{"u8.ToArray());
        await SendAsync(Encoding.UTF8.GetBytes(unsupported));
        await SendAsync(MessageSerializer.Serialize(Create(new RequestStatus(Guid.NewGuid()))));
        await SendAsync(MessageSerializer.Serialize(CreateTelemetry()));
        await SendAsync(MessageSerializer.Serialize(valid));

        Assert.Equal(valid, await received.Reader.ReadAsync(Token));

        async Task SendAsync(byte[] body)
        {
            await channel.BasicPublishAsync(
                MessagingTopology.ExchangeName, MessagingTopology.GetCommandRoutingKey(_droneId),
                mandatory: true, new BasicProperties { Persistent = true }, body, Token);
        }
    }

    [Fact]
    public async Task InitializeAsync_WhenTelemetryExpires_ShouldKeepCriticalEvents()
    {
        await using var channel = await _connection.Connection.CreateChannelAsync(
            cancellationToken: Token);
        await using var worker = _fixture.CreateWorker(_droneId);
        await worker.ConnectAsync(Token);
        var publisher = new MqttPublisher(worker);

        var ready = Create(new DroneReady(_droneId, _position, 95, 1));
        await publisher.PublishEventAsync(ready, Token);
        await publisher.PublishTelemetryAsync(CreateTelemetry(), Token);

        await WaitForCountAsync(1);
        Assert.Equal(1u, await channel.MessageCountAsync(MessagingTopology.EventsQueue, Token));

        await Task.Delay(MessagingTopology.TelemetryTtlMilliseconds, Token);
        await WaitForCountAsync(0);
        Assert.Null(await channel.BasicGetAsync(MessagingTopology.TelemetryQueue, true, Token));

        var message = await channel.BasicGetAsync(MessagingTopology.EventsQueue, true, Token);
        Assert.NotNull(message);
        Assert.Equal(MessageSerializer.Serialize(ready), message.Body.ToArray());

        async Task WaitForCountAsync(uint expected)
        {
            while (await channel.MessageCountAsync(MessagingTopology.TelemetryQueue, Token) != expected)
            {
                await Task.Delay(50, Token);
            }
        }
    }

    [Fact]
    public async Task ConsumeAsync_AfterBrokerRestart_ShouldRestoreBothSubscriptions()
    {
        var commands = Channel.CreateUnbounded<object>();
        var events = Channel.CreateUnbounded<object>();
        await using var worker = _fixture.CreateWorker(_droneId, Record(commands));
        await worker.ConnectAsync(Token);
        var publisher = new MqttPublisher(worker);
        var recovered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _connection.Connection.RecoverySucceededAsync += (_, _) =>
        {
            recovered.TrySetResult();
            return Task.CompletedTask;
        };

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var consume = _consumer.ConsumeEventsAsync(Record(events), stop.Token);

        try
        {
            await VerifyDeliveryAsync(1);
            await _fixture.RestartBrokerAsync(Token);
            await recovered.Task.WaitAsync(Token);
            await VerifyDeliveryAsync(2);
        }
        finally
        {
            stop.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consume);
        }

        async Task VerifyDeliveryAsync(long sequence)
        {
            var command = Create(new RequestStatus(_droneId));
            await _commands.PublishAsync(command, Token);
            Assert.Equal(command, await commands.Reader.ReadAsync(Token));

            var ready = Create(new DroneReady(_droneId, _position, 95, sequence));
            await publisher.PublishEventAsync(ready, Token);
            Assert.Equal(ready, await events.Reader.ReadAsync(Token));
        }
    }

    private MessageEnvelope<DroneTelemetry> CreateTelemetry()
    {
        return Create(new DroneTelemetry(
            _droneId, _position, 95, DroneReportedStatusDto.Idle, null, null, 1));
    }

    private static MessageEnvelope<TPayload> Create<TPayload>(TPayload payload)
        where TPayload : notnull
    {
        return MessageSerializer.Create(payload, DateTimeOffset.UtcNow, Guid.NewGuid());
    }

    private static TestMessageHandler Record(Channel<object> messages)
    {
        return new TestMessageHandler((message, token) =>
            messages.Writer.WriteAsync(message, token).AsTask());
    }

    public async Task DisposeAsync()
    {
        _timeout.Cancel();
        await _commands.DisposeAsync();
        await _connection.DisposeAsync();
        _timeout.Dispose();
    }
}
