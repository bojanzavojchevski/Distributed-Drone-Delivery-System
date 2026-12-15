using System.Text.Json.Serialization;

namespace Shared.Contracts.Messaging;

public sealed record MessageEnvelope<TPayload>(
    Guid MessageId,
    [property: JsonPropertyName("type")] string MessageType,
    int SchemaVersion,
    DateTimeOffset OccurredAt,
    Guid? CorrelationId,
    TPayload Payload)
    where TPayload : notnull;