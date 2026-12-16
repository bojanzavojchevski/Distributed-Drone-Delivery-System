using MQTTnet;
using MQTTnet.Protocol;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;
using Shared.Contracts.Telemetry;

namespace DroneWorker.Infrastructure.Messaging;

public sealed class MqttPublisher
{
    private readonly MqttConnection _connection;

    public MqttPublisher(MqttConnection connection)
    {
        _connection = connection;
    }

    public Task PublishEventAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        var body = MessageSerializer.Serialize(envelope);

        var droneId = envelope.Payload switch
        {
            DroneReady message => message.DroneId,
            MissionAccepted message => message.DroneId,
            MissionRejected message => message.DroneId,
            PackagePickedUp message => message.DroneId,
            DeliveryCompleted message => message.DroneId,
            PackageReleased message => message.DroneId,
            MissionFailed message => message.DroneId,
            DroneStatusReported message => message.DroneId,
            _ => throw new ArgumentException("Only drone events can be published.", nameof(envelope))
        };

        return PublishAsync(droneId, MessagingTopology.GetEventTopic(droneId),
            body, MqttQualityOfServiceLevel.AtLeastOnce, cancellationToken);
    }

    public Task PublishTelemetryAsync(
        MessageEnvelope<DroneTelemetry> envelope,
        CancellationToken cancellationToken = default)
    {
        var body = MessageSerializer.Serialize(envelope);
        var droneId = envelope.Payload.DroneId;

        return PublishAsync(droneId, MessagingTopology.GetTelemetryTopic(droneId),
            body, MqttQualityOfServiceLevel.AtMostOnce, cancellationToken);
    }

    private Task PublishAsync(
        Guid droneId,
        string topic,
        byte[] body,
        MqttQualityOfServiceLevel qualityOfService,
        CancellationToken cancellationToken)
    {
        if (droneId != _connection.DroneId)
        {
            throw new ArgumentException("Cannot publish for another drone.", nameof(droneId));
        }

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(body)
            .WithQualityOfServiceLevel(qualityOfService)
            .WithRetainFlag(false)
            .Build();

        return _connection.PublishAsync(message, cancellationToken);
    }
}
