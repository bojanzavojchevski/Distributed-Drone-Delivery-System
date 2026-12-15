namespace Shared.Contracts.Events;

public sealed record MissionRejected(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber,
    string Reason);