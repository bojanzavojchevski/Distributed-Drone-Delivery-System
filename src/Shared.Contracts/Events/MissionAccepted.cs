namespace Shared.Contracts.Events;

public sealed record MissionAccepted(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber);