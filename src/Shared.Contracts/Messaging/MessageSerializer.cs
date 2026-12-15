using System.Text.Json;
using System.Text.Json.Serialization;
using Shared.Contracts.Commands;
using Shared.Contracts.Events;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.Messaging;

public static class MessageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,

        Converters =
        {
            new JsonStringEnumConverter(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)
        }
    };

    private static readonly Dictionary<Type, string> RegisteredTypes = new()
    {
        // Commands
        [typeof(AssignMission)] = MessageTypes.AssignMission,
        [typeof(RequestStatus)] = MessageTypes.RequestStatus,
        [typeof(ResumeMission)] = MessageTypes.ResumeMission,
        [typeof(InjectLowBattery)] = MessageTypes.InjectLowBattery,

        // Events
        [typeof(DroneReady)] = MessageTypes.DroneReady,
        [typeof(MissionAccepted)] = MessageTypes.MissionAccepted,
        [typeof(MissionRejected)] = MessageTypes.MissionRejected,
        [typeof(PackagePickedUp)] = MessageTypes.PackagePickedUp,
        [typeof(DeliveryCompleted)] = MessageTypes.DeliveryCompleted,
        [typeof(PackageReleased)] = MessageTypes.PackageReleased,
        [typeof(MissionFailed)] = MessageTypes.MissionFailed,
        [typeof(DroneStatusReported)] = MessageTypes.DroneStatusReported,

        // Telemetry
        [typeof(DroneTelemetry)] = MessageTypes.DroneTelemetry
    };

    public static MessageEnvelope<TPayload> Create<TPayload>(
        TPayload payload,
        DateTimeOffset occurredAt,
        Guid? correlationId = null)
        where TPayload : notnull
    {
        var envelope = new MessageEnvelope<TPayload>(
            Guid.NewGuid(),
            GetMessageType<TPayload>(),
            MessageSchemaVersions.V1,
            occurredAt.ToUniversalTime(),
            correlationId,
            payload);

        ValidateEnvelope(envelope);

        return envelope;
    }

    public static byte[] Serialize<TPayload>(
        MessageEnvelope<TPayload> envelope)
        where TPayload : notnull
    {
        ValidateEnvelope(envelope);

        return JsonSerializer.SerializeToUtf8Bytes(
            envelope,
            Options);
    }

    public static MessageEnvelope<TPayload> Deserialize<TPayload>(
        ReadOnlySpan<byte> messageBody)
        where TPayload : notnull
    {
        var envelope = JsonSerializer
            .Deserialize<MessageEnvelope<TPayload>>(
                messageBody,
                Options);

        if (envelope is null)
        {
            throw new JsonException("Message envelope is missing.");
        }

        ValidateEnvelope(envelope);

        return envelope;
    }

    private static string GetMessageType<TPayload>()
    {
        if (!RegisteredTypes.TryGetValue(
                typeof(TPayload), out var messageType))
        {
            throw new JsonException(
                $"Unsupported message payload: {typeof(TPayload).Name}.");
        }

        return messageType;
    }

    private static void ValidateEnvelope<TPayload>(
        MessageEnvelope<TPayload> envelope)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (envelope.MessageId == Guid.Empty)
        {
            throw new JsonException("MessageId cannot be empty.");
        }

        if (envelope.MessageType != GetMessageType<TPayload>())
        {
            throw new JsonException(
                "Message type does not match the payload type.");
        }

        if (envelope.SchemaVersion != MessageSchemaVersions.V1)
        {
            throw new JsonException(
                $"Unsupported schema version: {envelope.SchemaVersion}.");
        }

        if (envelope.OccurredAt == default ||
            envelope.OccurredAt.Offset != TimeSpan.Zero)
        {
            throw new JsonException(
                "OccurredAt must be a valid UTC timestamp.");
        }

        if (envelope.CorrelationId == Guid.Empty)
        {
            throw new JsonException("CorrelationId cannot be empty.");
        }

        if (envelope.Payload is null)
        {
            throw new JsonException("Message payload is missing.");
        }

        MessageValidator.Validate(envelope.Payload);
    }
}