using System.Text;
using System.Text.Json;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.UnitTests.Messaging;

public class MessageRouterTests : IMessageHandler
{
    private readonly Guid _droneId = Guid.NewGuid();
    private object? _received;

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"type\":1}")]
    [InlineData("{\"type\":\"Unknown\"}")]
    [InlineData("{\"type\":\"RequestStatus\"}")]
    public async Task RouteCommandAsync_WithInvalidEnvelope_ShouldReject(string json)
    {
        Assert.False(await MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(_droneId),
            Encoding.UTF8.GetBytes(json), this, CancellationToken.None));
        Assert.Null(_received);
    }

    [Fact]
    public async Task RouteCommandAsync_WithUnsupportedSchemaOrWrongIdentity_ShouldReject()
    {
        var command = MessageSerializer.Create(new RequestStatus(_droneId), DateTimeOffset.UtcNow);
        var body = MessageSerializer.Serialize(command);
        var json = Encoding.UTF8.GetString(body).Replace("\"schemaVersion\":1", "\"schemaVersion\":2");

        Assert.False(await MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(_droneId),
            Encoding.UTF8.GetBytes(json), this, CancellationToken.None));
        Assert.False(await MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(Guid.NewGuid()), body, this, CancellationToken.None));
        Assert.Null(_received);
    }

    [Fact]
    public async Task RouteAsync_WithWrongCategoryOrRoutingKey_ShouldReject()
    {
        var position = new PositionDto(1, 2);
        var ready = MessageSerializer.Serialize(MessageSerializer.Create(
            new DroneReady(_droneId, position, 70, 1), DateTimeOffset.UtcNow));
        var telemetry = MessageSerializer.Serialize(MessageSerializer.Create(
            new DroneTelemetry(_droneId, position, 70, DroneReportedStatusDto.Idle, null, null, 1),
            DateTimeOffset.UtcNow));

        Assert.False(await MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(_droneId), ready, this, CancellationToken.None));
        Assert.False(await MessageRouter.RouteEventAsync(
            MessagingTopology.GetEventRoutingKey(_droneId), telemetry, this, CancellationToken.None));
        Assert.False(await MessageRouter.RouteEventAsync(
            MessagingTopology.GetEventRoutingKey(Guid.NewGuid()), ready, this, CancellationToken.None));
        Assert.False(await MessageRouter.RouteTelemetryAsync(
            MessagingTopology.GetTelemetryRoutingKey(_droneId), ready, this, CancellationToken.None));
        Assert.False(await MessageRouter.RouteTelemetryAsync(
            MessagingTopology.GetTelemetryRoutingKey(Guid.NewGuid()), telemetry, this, CancellationToken.None));
        Assert.Null(_received);
    }

    [Fact]
    public async Task RouteCommandAsync_WithValidCommand_ShouldPreserveTypedEnvelope()
    {
        var command = MessageSerializer.Create(
            new RequestStatus(_droneId), DateTimeOffset.UtcNow, Guid.NewGuid());

        Assert.True(await MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(_droneId),
            MessageSerializer.Serialize(command), this, CancellationToken.None));

        Assert.Equal(command, Assert.IsType<MessageEnvelope<RequestStatus>>(_received));
    }

    [Fact]
    public async Task RouteCommandAsync_WhenHandlerThrowsJsonException_ShouldPropagateFailure()
    {
        var command = MessageSerializer.Create(new InjectLowBattery(_droneId, 10), DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<JsonException>(() => MessageRouter.RouteCommandAsync(
            MessagingTopology.GetCommandTopic(_droneId),
            MessageSerializer.Serialize(command), this, CancellationToken.None));
    }

    Task IMessageHandler.HandleAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken)
    {
        if (envelope.Payload is InjectLowBattery)
        {
            throw new JsonException("Processing failed.");
        }

        _received = envelope;
        return Task.CompletedTask;
    }
}
