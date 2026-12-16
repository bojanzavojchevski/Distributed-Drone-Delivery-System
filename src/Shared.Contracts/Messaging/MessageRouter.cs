using System.Text.Json;
using Shared.Contracts.Commands;
using Shared.Contracts.Events;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.Messaging;

public static class MessageRouter
{
    public static Task<bool> RouteCommandAsync(
        string topic,
        ReadOnlyMemory<byte> body,
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        return ReadMessageType(body) switch
        {
            MessageTypes.AssignMission => DispatchAsync<AssignMission>(message => message.DroneId),
            MessageTypes.RequestStatus => DispatchAsync<RequestStatus>(message => message.DroneId),
            MessageTypes.ResumeMission => DispatchAsync<ResumeMission>(message => message.DroneId),
            MessageTypes.InjectLowBattery => DispatchAsync<InjectLowBattery>(message => message.DroneId),
            _ => Task.FromResult(false)
        };

        Task<bool> DispatchAsync<TPayload>(Func<TPayload, Guid> getDroneId)
            where TPayload : notnull
        {
            return HandleAsync<TPayload>(body, handler,
                message => topic == MessagingTopology.GetCommandTopic(getDroneId(message)),
                cancellationToken);
        }
    }

    public static Task<bool> RouteEventAsync(
        string routingKey,
        ReadOnlyMemory<byte> body,
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        return ReadMessageType(body) switch
        {
            MessageTypes.DroneReady => DispatchAsync<DroneReady>(message => message.DroneId),
            MessageTypes.MissionAccepted => DispatchAsync<MissionAccepted>(message => message.DroneId),
            MessageTypes.MissionRejected => DispatchAsync<MissionRejected>(message => message.DroneId),
            MessageTypes.PackagePickedUp => DispatchAsync<PackagePickedUp>(message => message.DroneId),
            MessageTypes.DeliveryCompleted => DispatchAsync<DeliveryCompleted>(message => message.DroneId),
            MessageTypes.PackageReleased => DispatchAsync<PackageReleased>(message => message.DroneId),
            MessageTypes.MissionFailed => DispatchAsync<MissionFailed>(message => message.DroneId),
            MessageTypes.DroneStatusReported => DispatchAsync<DroneStatusReported>(message => message.DroneId),
            _ => Task.FromResult(false)
        };

        Task<bool> DispatchAsync<TPayload>(Func<TPayload, Guid> getDroneId)
            where TPayload : notnull
        {
            return HandleAsync<TPayload>(body, handler,
                message => routingKey == MessagingTopology.GetEventRoutingKey(getDroneId(message)),
                cancellationToken);
        }
    }

    public static Task<bool> RouteTelemetryAsync(
        string routingKey,
        ReadOnlyMemory<byte> body,
        IMessageHandler handler,
        CancellationToken cancellationToken)
    {
        return HandleAsync<DroneTelemetry>(body, handler,
            message => routingKey == MessagingTopology.GetTelemetryRoutingKey(message.DroneId),
            cancellationToken);
    }

    private static string? ReadMessageType(ReadOnlyMemory<byte> body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("type", out var type) &&
                type.ValueKind == JsonValueKind.String)
            {
                return type.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            // Invalid UTF-8 in the type discriminator.
            return null;
        }

        return null;
    }

    private static async Task<bool> HandleAsync<TPayload>(
        ReadOnlyMemory<byte> body,
        IMessageHandler handler,
        Func<TPayload, bool> matchesRoute,
        CancellationToken cancellationToken)
        where TPayload : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();
        MessageEnvelope<TPayload> envelope;

        try
        {
            envelope = MessageSerializer.Deserialize<TPayload>(body.Span);
        }
        catch (JsonException)
        {
            return false;
        }

        if (!matchesRoute(envelope.Payload))
        {
            return false;
        }

        // A processing failure must never be classified as invalid input.
        await handler.HandleAsync(envelope, cancellationToken);
        return true;
    }
}
